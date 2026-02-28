using System;
using Havoc.Domain.Common;

namespace Havoc.Domain.Entities;

public enum AttendanceStatus
{
    Present = 0,
    Absent = 1,
    Late = 2,
    Excused = 3
}

public class AttendanceRecord : TenantEntity
{
    public Guid StudentId { get; set; }
    public required Student Student { get; set; }
    
    public Guid CourseId { get; set; }
    // public Course Course { get; set; } // When Course is implemented

    public DateTime Date { get; set; }
    public AttendanceStatus Status { get; set; }
    public Guid RecordedBy { get; set; }
    public string? Notes { get; set; }
}
