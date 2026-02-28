using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Havoc.Application.Common.Interfaces;
using Havoc.Infrastructure.Persistence;
using Havoc.Infrastructure.Services;
using Havoc.Infrastructure.Identity;

namespace Havoc.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── SQL Server ────────────────────────────────────────────────────────
        services.AddDbContext<HavocDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(HavocDbContext).Assembly.FullName)));

        // ── ASP.NET Core Identity (Supabase-like config) ──────────────────────
        services.AddIdentityApiEndpoints<ApplicationUser>(options =>
        {
            // Password policy
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = false; // keep UX friendly
            options.Password.RequireNonAlphanumeric = false;

            // Account lockout — blocks brute-force after 5 failed attempts
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.AllowedForNewUsers = true;

            // Require unique emails (like Supabase)
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<HavocDbContext>()
        .AddDefaultTokenProviders();

        // ── Bearer token lifetimes (Supabase defaults: 1h access, 60d refresh) ─
        // ASP.NET Identity's bearer token options
        services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
        {
            // Access token: 15 minutes (short-lived, limits damage if stolen)
            options.BearerTokenExpiration = TimeSpan.FromMinutes(15);

            // Refresh token: 30 days (long-lived, stored in DB via AspNetUserTokens)
            options.RefreshTokenExpiration = TimeSpan.FromDays(30);
        });

        // ── Application DB Context ────────────────────────────────────────────
        services.AddScoped<IApplicationDbContext>(provider =>
            provider.GetRequiredService<HavocDbContext>());

        // ── Tenant resolution ─────────────────────────────────────────────────
        services.AddScoped<ITenantContext, TenantContext>();

        // ── Gemini AI UI Generator ────────────────────────────────────────────
        services.AddHttpClient<IUiGeneratorService, GeminiUiGeneratorService>();

        return services;
    }
}
