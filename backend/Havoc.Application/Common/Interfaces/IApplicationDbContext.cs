using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Havoc.Domain.Entities;

namespace Havoc.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<Student> Students { get; }
    DbSet<AttendanceRecord> AttendanceRecords { get; }
    DbSet<FeeTransaction> FeeTransactions { get; }
    DbSet<Document> Documents { get; }
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
