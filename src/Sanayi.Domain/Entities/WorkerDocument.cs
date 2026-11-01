using Sanayi.Domain.Enums;

namespace Sanayi.Domain.Entities;

public class WorkerDocument
{
    public Guid Id { get; set; }
    public Guid WorkerId { get; set; }
    public WorkerProfile Worker { get; set; } = null!;

    public DocumentType Type { get; set; }

    /// <summary>Path relative to the uploads root. Files live outside wwwroot and are never public.</summary>
    public string FilePath { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public string? Note { get; set; }
    public DateTime UploadedAt { get; set; }
}
