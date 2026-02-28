using System;

namespace Havoc.Domain.Entities;

public enum SubscriptionStatus
{
    Active = 0,
    Expired = 1,
    Suspended = 2,
    Cancelled = 3,
    Trial = 4
}

public class Tenant
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Subdomain { get; set; }
    public SubscriptionStatus SubscriptionStatus { get; set; } = SubscriptionStatus.Active;
    public DateTime SubscriptionStartDate { get; set; }
    public DateTime? SubscriptionEndDate { get; set; }
    
    // Owned type / navigation property
    public required TenantConfiguration Configuration { get; set; }
    public required BrandingSettings Branding { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class TenantConfiguration
{
    public bool EnableNotifications { get; set; } = true;
    public bool EnableParentPortal { get; set; } = true;
    public string TimeZone { get; set; } = "UTC";
    public string CurrencyCode { get; set; } = "USD";
}

public class BrandingSettings
{
    public string? LogoUrl { get; set; }
    public string? PrimaryColor { get; set; } = "#3a4a9b"; // Default theme
    public string? SecondaryColor { get; set; } = "#4cba08"; // Default theme
    public string? FontUrl { get; set; }
}
