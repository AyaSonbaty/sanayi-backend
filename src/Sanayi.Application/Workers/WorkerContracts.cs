namespace Sanayi.Application.Workers;

public sealed record WorkerDocumentDto(
    Guid Id,
    string Type,
    string OriginalName,
    string ContentType,
    long SizeBytes,
    string Status,
    string? Note,
    DateTime UploadedAt);

/// <summary>The worker's own profile, as shown on the onboarding and status screens.</summary>
public sealed record WorkerProfileDto(
    string DisplayName,
    string? Bio,
    int YearsExperience,
    int PriceFrom,
    string? Phone,
    IReadOnlyList<Guid> CategoryIds,
    IReadOnlyList<Guid> AreaIds,
    string VerificationStatus,
    bool HasPhoto,
    DateTime? SubmittedAt,
    DateTime? ReviewedAt,
    string? AdminNote,
    string? RejectionReason,
    IReadOnlyList<WorkerDocumentDto> Documents);

// Every field is nullable so a missing field becomes a clean validation error.
public sealed record UpdateWorkerProfileRequest(
    string? DisplayName,
    string? Bio,
    int? YearsExperience,
    int? PriceFrom,
    string? Phone);

public sealed record SetCategoriesRequest(List<Guid>? CategoryIds);

public sealed record SetAreasRequest(List<Guid>? AreaIds);

public interface IWorkerProfileService
{
    Task<WorkerProfileDto> GetAsync(Guid userId, CancellationToken ct);

    Task<WorkerProfileDto> UpdateAsync(Guid userId, UpdateWorkerProfileRequest request, CancellationToken ct);

    Task<WorkerProfileDto> SetCategoriesAsync(Guid userId, SetCategoriesRequest request, CancellationToken ct);

    Task<WorkerProfileDto> SetAreasAsync(Guid userId, SetAreasRequest request, CancellationToken ct);
}
