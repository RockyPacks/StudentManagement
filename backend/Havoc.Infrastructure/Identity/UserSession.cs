using Microsoft.AspNetCore.Identity;

namespace Havoc.Infrastructure.Identity;

/// <summary>
/// Tracks active user sessions in the database.
/// This gives us Supabase-like session revocation:
/// deleting a row immediately invalidates that session's refresh token.
/// </summary>
public class UserSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>FK to AspNetUsers.Id</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Hashed refresh token — we never store the raw token.
    /// Compare using BCrypt or SHA-256.
    /// </summary>
    public string RefreshTokenHash { get; set; } = string.Empty;

    /// <summary>Device / browser info for the session list UI (like Supabase dashboard)</summary>
    public string? DeviceInfo { get; set; }

    /// <summary>IP address at time of login</summary>
    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }

    public bool IsActive => RevokedAt == null && DateTime.UtcNow < ExpiresAt;

    // Navigation
    public ApplicationUser User { get; set; } = null!;
}
