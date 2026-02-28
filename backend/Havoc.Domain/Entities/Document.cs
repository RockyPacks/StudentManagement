using System;
using Havoc.Domain.Common;

namespace Havoc.Domain.Entities;

public enum DocumentType
{
    Identification = 0,
    Transcript = 1,
    Contract = 2,
    Other = 3
}

public class Document : TenantEntity
{
    public Guid StudentId { get; set; }
    public required Student Student { get; set; }
    
    public required string FileName { get; set; }
    public required string FilePath { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public DocumentType Type { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
