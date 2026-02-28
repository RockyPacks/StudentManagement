using System;
using Havoc.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Havoc.Infrastructure.Services;

/// <summary>
/// Resolves the current tenant from the HTTP request.
/// Reads the "X-Tenant-Id" header (or falls back to a claim / query string as needed).
/// </summary>
public class TenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            if (context is null) return null;

            // 1. Try X-Tenant-Id header
            if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var headerValue)
                && Guid.TryParse(headerValue, out var tenantId))
            {
                return tenantId;
            }

            // 2. Try claim (e.g. from JWT)
            var claim = context.User?.FindFirst("tenant_id");
            if (claim is not null && Guid.TryParse(claim.Value, out var claimTenantId))
            {
                return claimTenantId;
            }

            return null;
        }
    }
}
