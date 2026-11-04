using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Common;
using Sanayi.Application.Workers;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed class VerificationService : IVerificationService
{
    private static readonly string[] AllMissing = { "profile", "categories", "areas", "idFront", "idBack" };

    private readonly SanayiDbContext _db;
    private readonly IClock _clock;

    public VerificationService(SanayiDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    // ------------------------------------------------------------------- read

    public async Task<WorkerVerificationDto> GetAsync(Guid userId, CancellationToken ct)
    {
        await WorkerAccess.LoadWorkerUserAsync(_db, userId, ct);

        var profile = await _db.WorkerProfiles
            .AsNoTracking()
            .Include(p => p.Categories)
            .Include(p => p.Areas)
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        return ToDto(profile);
    }

    public async Task<WorkerDashboardDto> GetDashboardAsync(Guid userId, CancellationToken ct)
    {
        var user = await WorkerAccess.LoadWorkerUserAsync(_db, userId, ct);

        var profile = await _db.WorkerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        var pending = await _db.Bookings.CountAsync(
            b => b.WorkerId == userId && b.Status == BookingStatus.Pending, ct);
        var accepted = await _db.Bookings.CountAsync(
            b => b.WorkerId == userId && b.Status == BookingStatus.Accepted, ct);
        var inProgress = await _db.Bookings.CountAsync(
            b => b.WorkerId == userId && b.Status == BookingStatus.InProgress, ct);
        var completed = await _db.Bookings.CountAsync(
            b => b.WorkerId == userId && b.Status == BookingStatus.Completed, ct);

        return new WorkerDashboardDto(
            profile?.DisplayName ?? user.FullName,
            (profile?.VerificationStatus ?? VerificationStatus.Draft).ToString(),
            pending, accepted, inProgress, completed);
    }

    // ----------------------------------------------------------------- submit

    public async Task<WorkerVerificationDto> SubmitAsync(Guid userId, CancellationToken ct)
    {
        await WorkerAccess.LoadWorkerUserAsync(_db, userId, ct);

        var profile = await LoadTrackedAsync(userId, ct);
        if (profile is null) throw Incomplete(AllMissing);

        if (profile.VerificationStatus is not (VerificationStatus.Draft or VerificationStatus.Rejected))
            throw new AppException(409, ErrorCodes.VerificationInvalidState);

        var missing = ComputeMissing(profile);
        if (missing.Count > 0) throw Incomplete(missing);

        var now = _clock.UtcNow;
        profile.VerificationStatus = VerificationStatus.UnderReview;
        profile.SubmittedAt = now;
        profile.ReviewedAt = null;
        profile.AdminNote = null;
        profile.RejectionReason = null;

        // A brand-new round: everything is waiting for the admin again.
        foreach (var doc in profile.Documents)
        {
            doc.Status = DocumentStatus.Pending;
            doc.Note = null;
        }

        await NotifyAdminsAsync(profile.DisplayName, userId, now, ct);
        await _db.SaveChangesAsync(ct);
        return ToDto(profile);
    }

    public async Task<WorkerVerificationDto> ResubmitAsync(Guid userId, CancellationToken ct)
    {
        await WorkerAccess.LoadWorkerUserAsync(_db, userId, ct);

        var profile = await LoadTrackedAsync(userId, ct)
            ?? throw new AppException(409, ErrorCodes.VerificationInvalidState);

        if (profile.VerificationStatus != VerificationStatus.NeedsCorrection)
            throw new AppException(409, ErrorCodes.VerificationInvalidState);

        // Everything the admin flagged must have been replaced (a new upload resets it to Pending).
        var outstanding = ComputeMissing(profile);
        outstanding.AddRange(profile.Documents
            .Where(d => d.Status == DocumentStatus.NeedsResubmit)
            .Select(d => WorkerAccess.CamelCase(d.Type.ToString())));
        if (outstanding.Count > 0) throw Incomplete(outstanding);

        var now = _clock.UtcNow;
        profile.VerificationStatus = VerificationStatus.UnderReview;
        profile.SubmittedAt = now;
        profile.ReviewedAt = null;
        profile.AdminNote = null;
        profile.RejectionReason = null;

        // Accepted documents stay accepted; the replaced ones wait for the admin.
        foreach (var doc in profile.Documents.Where(d => d.Status != DocumentStatus.Accepted))
        {
            doc.Status = DocumentStatus.Pending;
            doc.Note = null;
        }

        await NotifyAdminsAsync(profile.DisplayName, userId, now, ct);
        await _db.SaveChangesAsync(ct);
        return ToDto(profile);
    }

    // ---------------------------------------------------------------- helpers

    private Task<WorkerProfile?> LoadTrackedAsync(Guid userId, CancellationToken ct) =>
        _db.WorkerProfiles
            .Include(p => p.Categories)
            .Include(p => p.Areas)
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

    private async Task NotifyAdminsAsync(string workerName, Guid workerId, DateTime now, CancellationToken ct)
    {
        var adminIds = await _db.Users
            .Where(u => u.Role == UserRole.Admin && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(ct);

        foreach (var adminId in adminIds)
        {
            _db.Notifications.Add(WorkerAccess.NewNotification(
                adminId,
                NotificationType.NewVerificationSubmission,
                "طلب توثيق جديد",
                $"أرسل {workerName} ملفه للمراجعة.",
                workerId,
                now));
        }
    }

    /// <summary>What is still missing before the file can go to review.</summary>
    private static List<string> ComputeMissing(WorkerProfile profile)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(profile.DisplayName) || profile.PriceFrom <= 0) missing.Add("profile");
        if (profile.Categories.Count == 0) missing.Add("categories");
        if (profile.Areas.Count == 0) missing.Add("areas");
        if (!profile.Documents.Any(d => d.Type == DocumentType.IdFront)) missing.Add("idFront");
        if (!profile.Documents.Any(d => d.Type == DocumentType.IdBack)) missing.Add("idBack");
        return missing;
    }

    private static AppException Incomplete(IEnumerable<string> items)
    {
        var errors = new Dictionary<string, string[]>();
        foreach (var item in items) errors[item] = new[] { "required" };
        return new AppException(409, ErrorCodes.VerificationIncomplete, errors);
    }

    private static WorkerVerificationDto ToDto(WorkerProfile? profile)
    {
        if (profile is null)
        {
            return new WorkerVerificationDto(
                VerificationStatus.Draft.ToString(),
                null, null, null, null, null,
                Array.Empty<WorkerDocumentDto>(),
                AllMissing);
        }

        return new WorkerVerificationDto(
            profile.VerificationStatus.ToString(),
            profile.SubmittedAt,
            profile.ReviewedAt,
            profile.ReviewedAt ?? profile.SubmittedAt,
            profile.AdminNote,
            profile.RejectionReason,
            profile.Documents
                .OrderBy(d => d.Type)
                .Select(WorkerAccess.ToDto)
                .ToList(),
            ComputeMissing(profile));
    }
}
