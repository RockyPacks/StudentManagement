using System;
using System.Collections.Generic;
using Havoc.Domain.Common;

namespace Havoc.Domain.Entities;

public enum StudentStatus
{
    Active = 0,
    Inactive = 1,
    Suspended = 2,
    Graduated = 3
}

public class Student : TenantEntity
{
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public required string Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public StudentStatus Status { get; set; } = StudentStatus.Active;
    
    // Relationships
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
    public ICollection<FeeTransaction> FeeTransactions { get; set; } = [];
    public ICollection<Document> Documents { get; set; } = [];
}
