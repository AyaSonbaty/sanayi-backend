namespace Sanayi.Admin.Models;

// Mirrors the DTOs in the API's swagger.json (camelCase on the wire, matched case-insensitively).

public class UserDto
{
    public Guid Id { get; set; }
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Role { get; set; }
    public bool EmailConfirmed { get; set; }
}

public class AuthResponse
{
    public string? AccessToken { get; set; }
    public DateTime AccessTokenExpiresAt { get; set; }
    public string? RefreshToken { get; set; }
    public UserDto? User { get; set; }
}

public class LocalizedNameDto
{
    public string? Ar { get; set; }
    public string? En { get; set; }
}

public class WorkerDocumentDto
{
    public Guid Id { get; set; }
    public string? Type { get; set; }
    public string? OriginalName { get; set; }
    public string? ContentType { get; set; }
    public long SizeBytes { get; set; }
    public string? Status { get; set; }
    public string? Note { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class AdminQueueItemDto
{
    public Guid WorkerId { get; set; }
    public string? DisplayName { get; set; }
    public string? Status { get; set; }
    public List<LocalizedNameDto> Categories { get; set; } = new();
    public List<LocalizedNameDto> Areas { get; set; } = new();
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class AdminQueuePage
{
    public List<AdminQueueItemDto> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class AdminDashboardDto
{
    public int PendingCount { get; set; }
    public int ApprovedWorkers { get; set; }
    public int ActiveCategories { get; set; }
    public int BookingsThisMonth { get; set; }
    public List<AdminQueueItemDto> Pending { get; set; } = new();
}

public class AdminWorkerFileDto
{
    public Guid WorkerId { get; set; }
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public int YearsExperience { get; set; }
    public int PriceFrom { get; set; }
    public string? Status { get; set; }
    public List<LocalizedNameDto> Categories { get; set; } = new();
    public List<LocalizedNameDto> Areas { get; set; } = new();
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? AdminNote { get; set; }
    public string? RejectionReason { get; set; }
    public List<WorkerDocumentDto> Documents { get; set; } = new();
    public bool HasPhoto { get; set; }
}

public class AdminCategoryDto
{
    public Guid Id { get; set; }
    public string? NameAr { get; set; }
    public string? NameEn { get; set; }
    public string? IconName { get; set; }
    public bool IsBase { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
}

public class AdminReportPartyDto
{
    public Guid UserId { get; set; }
    public string? Name { get; set; }
    public string? Role { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}

public class AdminReportDto
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public string? Message { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? BookingStatus { get; set; }
    public string? BookingDescription { get; set; }
    public string? CategoryNameAr { get; set; }
    public string? CategoryNameEn { get; set; }
    public AdminReportPartyDto? Reporter { get; set; }
    public AdminReportPartyDto? Reported { get; set; }
}

public class AdminReportPage
{
    public List<AdminReportDto> Items { get; set; } = new();
    public int Total { get; set; }
}
