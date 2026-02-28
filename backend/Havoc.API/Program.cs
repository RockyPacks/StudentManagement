using Havoc.Infrastructure;
using Havoc.Infrastructure.Identity;
using Havoc.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ─── OpenAPI ────────────────────────────────────────────────────────────────
builder.Services.AddOpenApi();

// ─── HTTP Context (needed by TenantContext) ──────────────────────────────────
builder.Services.AddHttpContextAccessor();

// ─── Infrastructure: EF Core + SQL Server + Identity + Gemini ───────────────
builder.Services.AddInfrastructure(builder.Configuration);

// ─── Authorization ───────────────────────────────────────────────────────────
builder.Services.AddAuthorization();

// ─── CORS ─────────────────────────────────────────────────────────────────────
// Only allow requests from our own frontend origin.
// In production replace with your real domain (e.g. https://app.havoc.io).
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? ["http://localhost:5000", "https://localhost:5001",
        "http://localhost:7167", "https://localhost:7167"];

builder.Services.AddCors(options =>
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()));

// ─── Rate Limiting ────────────────────────────────────────────────────────────
// Protects /login and /register from brute-force attacks.
builder.Services.AddRateLimiter(options =>
{
    // Auth endpoints: max 10 requests per minute per IP
    options.AddFixedWindowLimiter("AuthPolicy", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });

    // General API: max 100 requests per minute per IP
    options.AddFixedWindowLimiter("ApiPolicy", limiterOptions =>
    {
        limiterOptions.PermitLimit = 100;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 5;
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

var app = builder.Build();

// ─── Dev-only middleware ──────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// ─── Pipeline order matters ───────────────────────────────────────────────────
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();

// ─── Identity Endpoints (/register, /login, /refresh, /logout) ───────────────
// Apply rate limiting to auth endpoints to prevent brute-force
app.MapIdentityApi<ApplicationUser>()
   .RequireRateLimiting("AuthPolicy");

// ─── API: Get current user profile ───────────────────────────────────────────
app.MapGet("/api/me", async (
    UserManager<ApplicationUser> userManager,
    ClaimsPrincipal user) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId == null) return Results.Unauthorized();

    var appUser = await userManager.FindByIdAsync(userId);
    if (appUser == null) return Results.NotFound();

    return Results.Ok(new
    {
        appUser.Id,
        appUser.Email,
        appUser.FirstName,
        appUser.LastName,
        appUser.Profession,
        HasCompletedOnboarding = !string.IsNullOrEmpty(appUser.Profession)
    });
})
.RequireAuthorization()
.RequireRateLimiting("ApiPolicy");

// ─── API: Save profession + generate AI theme ─────────────────────────────────
app.MapPost("/api/onboarding", async (
    [FromBody] OnboardingRequest request,
    UserManager<ApplicationUser> userManager,
    IUiGeneratorService uiService,
    ClaimsPrincipal user) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId == null) return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(request.Profession))
        return Results.BadRequest("Profession cannot be empty.");

    var appUser = await userManager.FindByIdAsync(userId);
    if (appUser == null) return Results.NotFound();

    // Sanitize: max 100 chars, strip control characters
    var profession = new string(
        request.Profession.Trim()
            .Take(100)
            .Where(c => !char.IsControl(c))
            .ToArray());

    appUser.Profession = profession;
    var updateResult = await userManager.UpdateAsync(appUser);

    if (!updateResult.Succeeded)
        return Results.Problem("Failed to save profession.");

    var theme = await uiService.GenerateThemeAsync(profession);
    return Results.Ok(theme);
})
.RequireAuthorization()
.RequireRateLimiting("ApiPolicy");

// ─── API: Re-fetch AI theme for existing profession ───────────────────────────
app.MapGet("/api/ui-config", async (
    UserManager<ApplicationUser> userManager,
    IUiGeneratorService uiService,
    ClaimsPrincipal user) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId == null) return Results.Unauthorized();

    var appUser = await userManager.FindByIdAsync(userId);
    if (appUser == null || string.IsNullOrEmpty(appUser.Profession))
        return Results.BadRequest("Profession not set.");

    var theme = await uiService.GenerateThemeAsync(appUser.Profession);
    return Results.Ok(theme);
})
.RequireAuthorization()
.RequireRateLimiting("ApiPolicy");

app.Run();

internal record OnboardingRequest(string Profession);
