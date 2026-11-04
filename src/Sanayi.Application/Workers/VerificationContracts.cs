namespace Sanayi.Application.Workers;

public sealed record PhotoResultDto(bool HasPhoto);

/// <summary>A file ready to stream to the caller. The controller owns (and disposes) the stream.</summary>
public sealed record FileDownload(Stream Content, string ContentType);

/// <summary>
/// The worker's verification status screen. <c>Missing</c> lists what is still needed before submit:
/// profile, categories, areas, idFront, idBack.
/// </summary>
public sealed record WorkerVerificationDto(
    string Status,
    DateTime? SubmittedAt,
    DateTime? ReviewedAt,
    DateTime? UpdatedAt,
    string? AdminNote,
    string? RejectionReason,
    IReadOnlyList<WorkerDocumentDto> Documents,
    IReadOnlyList<string> Missing);

/// <summary>Counts are zero until the booking lifecycle exists (phase 3).</summary>
public sealed record WorkerDashboardDto(
    string DisplayName,
    string VerificationStatus,
    int NewRequests,
    int AcceptedRequests,
    int InProgressRequests,
    int CompletedRequests);

public interface IWorkerDocumentService
{
    /// <param name="type">IdFront, IdBack or Proof. One document per type: a new upload replaces the old one.</param>
    Task<WorkerDocumentDto> UploadDocumentAsync(
        Guid userId, string? type, string fileName, byte[] content, CancellationToken ct);

    Task DeleteDocumentAsync(Guid userId, Guid documentId, CancellationToken ct);

    Task<FileDownload> OpenDocumentAsync(Guid userId, Guid documentId, CancellationToken ct);

    Task<PhotoResultDto> SetPhotoAsync(Guid userId, string fileName, byte[] content, CancellationToken ct);

    Task<FileDownload> OpenPhotoAsync(Guid userId, CancellationToken ct);
}

public interface IVerificationService
{
    Task<WorkerVerificationDto> GetAsync(Guid userId, CancellationToken ct);

    /// <summary>Draft or Rejected to UnderReview. Needs the full profile and both ID documents.</summary>
    Task<WorkerVerificationDto> SubmitAsync(Guid userId, CancellationToken ct);

    /// <summary>NeedsCorrection to UnderReview, once no document is flagged NeedsResubmit.</summary>
    Task<WorkerVerificationDto> ResubmitAsync(Guid userId, CancellationToken ct);

    Task<WorkerDashboardDto> GetDashboardAsync(Guid userId, CancellationToken ct);
}
