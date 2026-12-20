using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Common;
using Sanayi.Application.Workers;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed class AdminVerificationService : IAdminVerificationService
{
    private const int MaxNoteLength = 200;

    // سبب الرفض بيتكوّن من «السبب الجاهز: التفاصيل» فبياخد مساحة أكبر من الملاحظة.
    private const int MaxReasonLength = 500;
    private const int MaxDocumentNoteLength = 300;
    private const int MaxPageSize = 50;
    private const int DashboardPendingCount = 5;

    private readonly SanayiDbContext _db;
    private readonly IFileStorage _storage;
    private readonly IClock _clock;

    public AdminVerificationService(SanayiDbContext db, IFileStorage storage, IClock clock)
    {
        _db = db;
        _storage = storage;
        _clock = clock;
    }

    // -------------------------------------------------------------- dashboard

    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct)
    {
        var pendingCount = await _db.WorkerProfiles
            .CountAsync(p => p.VerificationStatus == VerificationStatus.UnderReview, ct);
        var approvedWorkers = await _db.WorkerProfiles
            .CountAsync(p => p.VerificationStatus == VerificationStatus.Approved, ct);
        var activeCategories = await _db.Categories.CountAsync(c => c.IsActive, ct);

        var now = _clock.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var bookingsThisMonth = await _db.Bookings.CountAsync(b => b.CreatedAt >= monthStart, ct);

        var oldestPending = await _db.WorkerProfiles
            .AsNoTracking()
            .Where(p => p.VerificationStatus == VerificationStatus.UnderReview)
            .OrderBy(p => p.SubmittedAt)
            .ThenBy(p => p.UserId)
            .Take(DashboardPendingCount)
            .ToListAsync(ct);

        var items = await BuildItemsAsync(oldestPending, ct);
        return new AdminDashboardDto(pendingCount, approvedWorkers, activeCategories, bookingsThisMonth, items);
    }

    // ------------------------------------------------------------------ queue

    public async Task<AdminQueuePage> GetQueueAsync(
        string? status, string? query, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var key = string.IsNullOrWhiteSpace(status) ? "underreview" : status.Trim().ToLowerInvariant();

        IQueryable<WorkerProfile> profiles = _db.WorkerProfiles.AsNoTracking();
        var oldestFirst = false;

        switch (key)
        {
            case "underreview":
                profiles = profiles.Where(p => p.VerificationStatus == VerificationStatus.UnderReview);
                oldestFirst = true;
                break;
            case "needscorrection":
                profiles = profiles.Where(p => p.VerificationStatus == VerificationStatus.NeedsCorrection);
                break;
            case "reviewed":
                profiles = profiles.Where(p =>
                    p.VerificationStatus == VerificationStatus.Approved
                    || p.VerificationStatus == VerificationStatus.Rejected);
                break;
            default:
                throw AppException.Validation("status", "invalid");
        }

        var term = query?.Trim();
        if (!string.IsNullOrEmpty(term))
            profiles = profiles.Where(p => p.DisplayName.Contains(term));

        var total = await profiles.CountAsync(ct);

        IOrderedQueryable<WorkerProfile> ordered = oldestFirst
            ? profiles.OrderBy(p => p.SubmittedAt).ThenBy(p => p.UserId)
            : profiles.OrderByDescending(p => p.ReviewedAt).ThenByDescending(p => p.SubmittedAt).ThenBy(p => p.UserId);

        var pageRows = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = await BuildItemsAsync(pageRows, ct);
        return new AdminQueuePage(items, total, page, pageSize);
    }

    // ------------------------------------------------------------ file detail

    public async Task<AdminWorkerFileDto> GetFileAsync(Guid workerId, CancellationToken ct)
    {
        var profile = await _db.WorkerProfiles
            .AsNoTracking()
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == workerId, ct);

        if (profile is null || profile.VerificationStatus == VerificationStatus.Draft)
            throw new AppException(404, ErrorCodes.NotFound);

        var item = (await BuildItemsAsync(new List<WorkerProfile> { profile }, ct))[0];

        return new AdminWorkerFileDto(
            profile.UserId,
            profile.DisplayName,
            profile.Bio,
            profile.YearsExperience,
            profile.PriceFrom,
            profile.VerificationStatus.ToString(),
            item.Categories,
            item.Areas,
            profile.SubmittedAt,
            profile.ReviewedAt,
            profile.AdminNote,
            profile.RejectionReason,
            profile.Documents
                .OrderBy(d => d.Type)
                .Select(WorkerAccess.ToDto)
                .ToList(),
            !string.IsNullOrEmpty(profile.PhotoPath));
    }

    public async Task<FileDownload> OpenDocumentAsync(Guid workerId, Guid documentId, CancellationToken ct)
    {
        var doc = await _db.WorkerDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.WorkerId == workerId, ct)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        var stream = _storage.TryOpenRead(doc.FilePath)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        return new FileDownload(stream, doc.ContentType);
    }

    public async Task<FileDownload> OpenPhotoAsync(Guid workerId, CancellationToken ct)
    {
        // Same rule as GetFileAsync: a Draft profile has not been submitted, so the admin cannot see it.
        var path = await _db.WorkerProfiles
            .AsNoTracking()
            .Where(p => p.UserId == workerId && p.VerificationStatus != VerificationStatus.Draft)
            .Select(p => p.PhotoPath)
            .FirstOrDefaultAsync(ct);

        if (string.IsNullOrEmpty(path)) throw new AppException(404, ErrorCodes.NotFound);

        var stream = _storage.TryOpenRead(path)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        // The extension was chosen from the file's magic bytes when it was saved.
        var contentType = path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            ? "image/png"
            : "image/jpeg";

        return new FileDownload(stream, contentType);
    }

    // ---------------------------------------------------------------- actions

    public async Task<AdminWorkerFileDto> ApproveAsync(Guid workerId, CancellationToken ct)
    {
        var profile = await LoadForReviewAsync(workerId, ct);
        var now = _clock.UtcNow;

        profile.VerificationStatus = VerificationStatus.Approved;
        profile.ReviewedAt = now;
        profile.AdminNote = null;
        profile.RejectionReason = null;

        foreach (var doc in profile.Documents)
        {
            doc.Status = DocumentStatus.Accepted;
            doc.Note = null;
        }

        _db.Notifications.Add(WorkerAccess.NewNotification(
            workerId,
            NotificationType.VerificationApproved,
            "تم توثيق ملفك",
            "أصبح ملفك ظاهرًا للعملاء ويمكنك الآن استقبال الطلبات.",
            workerId,
            now));

        await _db.SaveChangesAsync(ct);
        return await GetFileAsync(workerId, ct);
    }

    public async Task<AdminWorkerFileDto> RequestCorrectionAsync(
        Guid workerId, RequestCorrectionRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();

        var note = request.Note?.Trim() ?? string.Empty;
        if (note.Length == 0) errors["note"] = new[] { "required" };
        else if (note.Length > MaxNoteLength) errors["note"] = new[] { "too_long" };

        var flagged = (request.Documents ?? new List<CorrectionDocumentRequest>())
            .Where(d => d.Id.HasValue)
            .GroupBy(d => d.Id!.Value)
            .Select(g => g.Last())
            .ToList();

        if (flagged.Count == 0) errors["documents"] = new[] { "required" };
        else if (flagged.Any(d => (d.Note?.Trim().Length ?? 0) > MaxDocumentNoteLength))
            errors["documents"] = new[] { "too_long" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        var profile = await LoadForReviewAsync(workerId, ct);

        var knownIds = profile.Documents.Select(d => d.Id).ToHashSet();
        if (flagged.Any(f => !knownIds.Contains(f.Id!.Value)))
            throw AppException.Validation("documents", "invalid");

        var now = _clock.UtcNow;

        foreach (var doc in profile.Documents)
        {
            var flag = flagged.FirstOrDefault(f => f.Id == doc.Id);
            if (flag is not null)
            {
                doc.Status = DocumentStatus.NeedsResubmit;
                var docNote = flag.Note?.Trim();
                doc.Note = string.IsNullOrEmpty(docNote) ? null : docNote;
            }
            else
            {
                doc.Status = DocumentStatus.Accepted;
                doc.Note = null;
            }
        }

        profile.VerificationStatus = VerificationStatus.NeedsCorrection;
        profile.ReviewedAt = now;
        profile.AdminNote = note;
        profile.RejectionReason = null;

        _db.Notifications.Add(WorkerAccess.NewNotification(
            workerId,
            NotificationType.VerificationNeedsCorrection,
            "يلزم تعديل بعض الوثائق",
            note,
            workerId,
            now));

        await _db.SaveChangesAsync(ct);
        return await GetFileAsync(workerId, ct);
    }

    public async Task<AdminWorkerFileDto> RejectAsync(
        Guid workerId, RejectRequest request, CancellationToken ct)
    {
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (reason.Length == 0) throw AppException.Validation("reason", "required");
        if (reason.Length > MaxReasonLength) throw AppException.Validation("reason", "too_long");

        var profile = await LoadForReviewAsync(workerId, ct);
        var now = _clock.UtcNow;

        profile.VerificationStatus = VerificationStatus.Rejected;
        profile.ReviewedAt = now;
        profile.RejectionReason = reason;
        profile.AdminNote = null;

        _db.Notifications.Add(WorkerAccess.NewNotification(
            workerId,
            NotificationType.VerificationRejected,
            "لم يتم توثيق ملفك",
            reason,
            workerId,
            now));

        await _db.SaveChangesAsync(ct);
        return await GetFileAsync(workerId, ct);
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>The file must exist and be waiting for a decision. Anything else is a conflict.</summary>
    private async Task<WorkerProfile> LoadForReviewAsync(Guid workerId, CancellationToken ct)
    {
        var profile = await _db.WorkerProfiles
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == workerId, ct);

        if (profile is null || profile.VerificationStatus == VerificationStatus.Draft)
            throw new AppException(404, ErrorCodes.NotFound);

        if (profile.VerificationStatus != VerificationStatus.UnderReview)
            throw new AppException(409, ErrorCodes.VerificationInvalidState);

        return profile;
    }

    /// <summary>Adds category and area names to a page of profiles with two joined queries (no navigations).</summary>
    private async Task<List<AdminQueueItemDto>> BuildItemsAsync(List<WorkerProfile> profiles, CancellationToken ct)
    {
        if (profiles.Count == 0) return new List<AdminQueueItemDto>();

        var ids = profiles.Select(p => p.UserId).ToList();

        var categoryRows = await (
            from wc in _db.WorkerCategories
            join c in _db.Categories on wc.CategoryId equals c.Id
            where ids.Contains(wc.WorkerId)
            select new { wc.WorkerId, c.NameAr, c.NameEn, c.SortOrder })
            .ToListAsync(ct);

        var areaRows = await (
            from wa in _db.WorkerAreas
            join a in _db.Areas on wa.AreaId equals a.Id
            where ids.Contains(wa.WorkerId)
            select new { wa.WorkerId, a.NameAr, a.NameEn, a.SortOrder })
            .ToListAsync(ct);

        return profiles
            .Select(profile => new AdminQueueItemDto(
                profile.UserId,
                profile.DisplayName,
                profile.VerificationStatus.ToString(),
                categoryRows
                    .Where(r => r.WorkerId == profile.UserId)
                    .OrderBy(r => r.SortOrder)
                    .Select(r => new LocalizedNameDto(r.NameAr, r.NameEn))
                    .ToList(),
                areaRows
                    .Where(r => r.WorkerId == profile.UserId)
                    .OrderBy(r => r.SortOrder)
                    .Select(r => new LocalizedNameDto(r.NameAr, r.NameEn))
                    .ToList(),
                profile.SubmittedAt,
                profile.ReviewedAt))
            .ToList();
    }
}
