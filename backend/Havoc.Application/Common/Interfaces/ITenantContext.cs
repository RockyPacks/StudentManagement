using System;

namespace Havoc.Application.Common.Interfaces;

public interface ITenantContext
{
    Guid? TenantId { get; }
}
