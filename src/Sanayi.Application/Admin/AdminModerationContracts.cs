namespace Sanayi.Application.Admin;

/// <summary>
/// One side of a report. <c>Role</c> is "Customer" or "Worker". <c>IsDeleted</c> means the owner deleted
/// the account (nothing is left to suspend or bring back).
/// </summary>
public sealed record AdminReportPartyDto(
    Guid UserId,
    string Name,
    string Role,
    bool IsActive,
    bool IsDeleted);

/// <summary>
/// A "report a problem" sent from an In Progress booking, with what the admin needs to decide:
/// who reported, who the report is about (the other side of the booking), and the booking itself.
/// </summary>
public sealed record AdminReportDto(
    Guid Id,
    Guid BookingId,
    string Message,
    DateTime CreatedAt,
    string BookingStatus,
    string BookingDescription,
    string CategoryNameAr,
    string CategoryNameEn,
    AdminReportPartyDto Reporter,
    AdminReportPartyDto Reported);

public sealed record AdminReportPage(IReadOnlyList<AdminReportDto> Items, int Total);

/// <summary>Reports of problems and suspending or restoring accounts (admins only).</summary>
public interface IAdminModerationService
{
    /// <summary>Newest first.</summary>
    Task<AdminReportPage> GetReportsAsync(int page, int pageSize, CancellationToken ct);

    /// <summary>
    /// The account cannot sign in or refresh a session any more, and a suspended worker leaves search.
    /// Idempotent. 403 for an admin account, 409 account_deleted for a deleted one, 404 when unknown.
    /// </summary>
    Task SuspendAsync(Guid userId, CancellationToken ct);

    /// <summary>Same rules as <see cref="SuspendAsync"/>, in the other direction.</summary>
    Task ReactivateAsync(Guid userId, CancellationToken ct);
}
