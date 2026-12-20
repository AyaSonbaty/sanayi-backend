namespace Sanayi.Application.Workers;

public sealed record LocalizedNameDto(string Ar, string En);

public sealed record AdminQueueItemDto(
    Guid WorkerId,
    string DisplayName,
    string Status,
    IReadOnlyList<LocalizedNameDto> Categories,
    IReadOnlyList<LocalizedNameDto> Areas,
    DateTime? SubmittedAt,
    DateTime? ReviewedAt);

public sealed record AdminQueuePage(
    IReadOnlyList<AdminQueueItemDto> Items,
    int Total,
    int Page,
    int PageSize);

public sealed record AdminDashboardDto(
    int PendingCount,
    int ApprovedWorkers,
    int ActiveCategories,
    int BookingsThisMonth,
    IReadOnlyList<AdminQueueItemDto> Pending);

/// <summary>One worker's file as the admin reviews it. Documents are streamed by a separate endpoint.</summary>
public sealed record AdminWorkerFileDto(
    Guid WorkerId,
    string DisplayName,
    string? Bio,
    int YearsExperience,
    int PriceFrom,
    string Status,
    IReadOnlyList<LocalizedNameDto> Categories,
    IReadOnlyList<LocalizedNameDto> Areas,
    DateTime? SubmittedAt,
    DateTime? ReviewedAt,
    string? AdminNote,
    string? RejectionReason,
    IReadOnlyList<WorkerDocumentDto> Documents,
    bool HasPhoto);

public sealed record CorrectionDocumentRequest(Guid? Id, string? Note);

public sealed record RequestCorrectionRequest(string? Note, List<CorrectionDocumentRequest>? Documents);

public sealed record RejectRequest(string? Reason);

public interface IAdminVerificationService
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct);

    /// <param name="status">UnderReview (default), NeedsCorrection or Reviewed (approved or rejected).</param>
    Task<AdminQueuePage> GetQueueAsync(string? status, string? query, int page, int pageSize, CancellationToken ct);

    Task<AdminWorkerFileDto> GetFileAsync(Guid workerId, CancellationToken ct);

    Task<FileDownload> OpenDocumentAsync(Guid workerId, Guid documentId, CancellationToken ct);

    /// <summary>The worker's profile photo, for the review screen. 404 when there is no file or no photo.</summary>
    Task<FileDownload> OpenPhotoAsync(Guid workerId, CancellationToken ct);

    Task<AdminWorkerFileDto> ApproveAsync(Guid workerId, CancellationToken ct);

    Task<AdminWorkerFileDto> RequestCorrectionAsync(Guid workerId, RequestCorrectionRequest request, CancellationToken ct);

    Task<AdminWorkerFileDto> RejectAsync(Guid workerId, RejectRequest request, CancellationToken ct);
}
