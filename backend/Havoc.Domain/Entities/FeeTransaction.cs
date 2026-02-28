using System;
using Havoc.Domain.Common;

namespace Havoc.Domain.Entities;

public enum TransactionType
{
    Charge = 0,
    Payment = 1,
    Refund = 2,
    Adjustment = 3
}

public enum PaymentMethod
{
    Cash = 0,
    BankTransfer = 1,
    Card = 2,
    Other = 3
}

public enum TransactionStatus
{
    Pending = 0,
    Completed = 1,
    Failed = 2,
    Cancelled = 3
}

public class FeeTransaction : TenantEntity
{
    public Guid StudentId { get; set; }
    public required Student Student { get; set; }
    
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
    public DateTime TransactionDate { get; set; }
    public string? Description { get; set; }
    public TransactionStatus Status { get; set; }
}
