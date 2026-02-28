using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components;

namespace Havoc.Frontend.Services;

/// <summary>
/// Supabase-like auth state provider for Blazor WASM.
///
/// Token strategy:
///   - Access token:  JWT, 15 minutes, stored in localStorage
///   - Refresh token: Opaque, 30 days, stored in localStorage
///   - Auto-refresh:  Silently refreshes the access token 2 minutes before expiry
///   - On 401:        Attempts refresh → if fails, logs out
///
/// This mirrors Supabase's client-side auth behaviour exactly.
/// </summary>
public class CustomAuthenticationStateProvider : AuthenticationStateProvider, IAsyncDisposable
{
    private readonly HttpClient _httpClient;
    private readonly LocalStorageService _localStorage;
    private readonly NavigationManager _navigation;
    private readonly AuthenticationState _anonymous;

    // Background timer that silently refreshes the token
    private Timer? _refreshTimer;

    // How many minutes before expiry to trigger a refresh
    private const int RefreshBeforeExpiryMinutes = 2;

    public CustomAuthenticationStateProvider(
        HttpClient httpClient,
        LocalStorageService localStorage,
        NavigationManager navigation)
    {
        _httpClient = httpClient;
        _localStorage = localStorage;
        _navigation = navigation;
        _anonymous = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
    }

    // ── Core: Get current auth state ─────────────────────────────────────────

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _localStorage.GetItemAsync<string>("authToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;
            return _anonymous;
        }

        // Check if the token is already expired
        if (IsTokenExpired(token))
        {
            // Try to silently refresh before giving up
            var refreshed = await TryRefreshTokenAsync();
            if (!refreshed)
            {
                await LogoutAsync();
                return _anonymous;
            }

            token = await _localStorage.GetItemAsync<string>("authToken") ?? "";
        }

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return new AuthenticationState(
            new ClaimsPrincipal(
                new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt")));
    }

    // ── Login: store tokens + start auto-refresh timer ───────────────────────

    public async Task MarkUserAsAuthenticatedAsync(string accessToken, string? refreshToken)
    {
        await _localStorage.SetItemAsync("authToken", accessToken);

        if (!string.IsNullOrEmpty(refreshToken))
            await _localStorage.SetItemAsync("refreshToken", refreshToken);

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        var authenticatedUser = new ClaimsPrincipal(
            new ClaimsIdentity(ParseClaimsFromJwt(accessToken), "jwt"));

        NotifyAuthenticationStateChanged(
            Task.FromResult(new AuthenticationState(authenticatedUser)));

        // Schedule silent refresh before the token expires
        ScheduleTokenRefresh(accessToken);
    }

    // ── Logout: clear everything ─────────────────────────────────────────────

    public async Task LogoutAsync()
    {
        _refreshTimer?.Dispose();
        _refreshTimer = null;

        await _localStorage.RemoveItemAsync("authToken");
        await _localStorage.RemoveItemAsync("refreshToken");
        _httpClient.DefaultRequestHeaders.Authorization = null;

        NotifyAuthenticationStateChanged(Task.FromResult(_anonymous));
    }

    // ── 401 handler: try refresh, then logout ────────────────────────────────

    public async Task HandleUnauthorizedAsync()
    {
        var refreshed = await TryRefreshTokenAsync();
        if (!refreshed)
        {
            await LogoutAsync();
            _navigation.NavigateTo("/login", forceLoad: true);
        }
    }

    // ── Silent token refresh (Supabase-style) ────────────────────────────────

    private async Task<bool> TryRefreshTokenAsync()
    {
        try
        {
            var refreshToken = await _localStorage.GetItemAsync<string>("refreshToken");
            if (string.IsNullOrEmpty(refreshToken)) return false;

            // Call Identity's built-in /refresh endpoint
            var response = await _httpClient.PostAsJsonAsync("/refresh", new
            {
                refreshToken
            });

            if (!response.IsSuccessStatusCode) return false;

            var content = await response.Content.ReadAsStringAsync();
            var tokens = JsonSerializer.Deserialize<TokenResponse>(content,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (tokens?.AccessToken == null) return false;

            // Store new tokens (Identity rotates the refresh token on each use)
            await _localStorage.SetItemAsync("authToken", tokens.AccessToken);
            if (!string.IsNullOrEmpty(tokens.RefreshToken))
                await _localStorage.SetItemAsync("refreshToken", tokens.RefreshToken);

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

            var user = new ClaimsPrincipal(
                new ClaimsIdentity(ParseClaimsFromJwt(tokens.AccessToken), "jwt"));

            NotifyAuthenticationStateChanged(
                Task.FromResult(new AuthenticationState(user)));

            ScheduleTokenRefresh(tokens.AccessToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // ── Schedule background refresh ───────────────────────────────────────────

    private void ScheduleTokenRefresh(string accessToken)
    {
        _refreshTimer?.Dispose();

        var expiry = GetTokenExpiry(accessToken);
        if (expiry == null) return;

        var refreshIn = expiry.Value
            .Subtract(DateTime.UtcNow)
            .Subtract(TimeSpan.FromMinutes(RefreshBeforeExpiryMinutes));

        if (refreshIn <= TimeSpan.Zero)
        {
            // Already near expiry — refresh immediately
            _ = TryRefreshTokenAsync();
            return;
        }

        _refreshTimer = new Timer(async _ =>
        {
            await TryRefreshTokenAsync();
        }, null, refreshIn, Timeout.InfiniteTimeSpan);
    }

    // ── JWT helpers ───────────────────────────────────────────────────────────

    private bool IsTokenExpired(string jwt)
    {
        var expiry = GetTokenExpiry(jwt);
        return expiry == null || expiry.Value <= DateTime.UtcNow;
    }

    private DateTime? GetTokenExpiry(string jwt)
    {
        try
        {
            var claims = ParseClaimsFromJwt(jwt);
            var expClaim = claims.FirstOrDefault(c => c.Type == "exp")?.Value;
            if (expClaim == null) return null;

            var epoch = long.Parse(expClaim);
            return DateTimeOffset.FromUnixTimeSeconds(epoch).UtcDateTime;
        }
        catch
        {
            return null;
        }
    }

    private IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        try
        {
            var payload = jwt.Split('.')[1];
            var jsonBytes = ParseBase64WithoutPadding(payload);
            var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes);
            return keyValuePairs?
                       .Select(kvp => new Claim(kvp.Key, kvp.Value?.ToString() ?? ""))
                   ?? Enumerable.Empty<Claim>();
        }
        catch
        {
            return Enumerable.Empty<Claim>();
        }
    }

    private static byte[] ParseBase64WithoutPadding(string base64)
    {
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }
        return Convert.FromBase64String(base64);
    }

    // ── Cleanup ───────────────────────────────────────────────────────────────

    public async ValueTask DisposeAsync()
    {
        _refreshTimer?.Dispose();
        await Task.CompletedTask;
    }

    // ── DTOs ──────────────────────────────────────────────────────────────────

    private class TokenResponse
    {
        [JsonPropertyName("accessToken")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("refreshToken")]
        public string? RefreshToken { get; set; }

        [JsonPropertyName("expiresIn")]
        public int ExpiresIn { get; set; }
    }
}
