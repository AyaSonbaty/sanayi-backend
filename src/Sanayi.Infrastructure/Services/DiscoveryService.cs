using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Bookings;
using Sanayi.Application.Common;
using Sanayi.Application.Workers;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// Search and public profiles. Only workers who are Approved and whose account is active exist here;
/// every other worker is invisible to customers (the server enforces it, not the app).
/// </summary>
public sealed class DiscoveryService : IDiscoveryService
{
    private const int MaxPageSize = 50;
    private const int RecentReviewCount = 3;

    private readonly SanayiDbContext _db;
    private readonly IFileStorage _storage;

    public DiscoveryService(SanayiDbContext db, IFileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<WorkerPageDto> SearchAsync(
        Guid? categoryId,
        Guid? areaId,
        string? query,
        string? sort,
        decimal? minRating,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var workers = _db.WorkerProfiles
            .AsNoTracking()
            .Where(p => p.VerificationStatus == VerificationStatus.Approved && p.User.IsActive);

        // A worker with several specialties matches the filter through any of them.
        if (categoryId is Guid category)
            workers = workers.Where(p => p.Categories.Any(c => c.CategoryId == category && c.Category.IsActive));

        if (areaId is Guid area)
            workers = workers.Where(p => p.Areas.Any(a => a.AreaId == area));

        var text = query?.Trim();
        if (!string.IsNullOrEmpty(text))
        {
            workers = workers.Where(p =>
                p.DisplayName.Contains(text) ||
                p.Categories.Any(c => c.Category.IsActive &&
                    (c.Category.NameAr.Contains(text) || c.Category.NameEn.Contains(text))));
        }

        if (minRating is decimal min && min > 0)
            workers = workers.Where(p => p.RatingCount > 0 && p.RatingAvg >= min);

        var total = await workers.CountAsync(ct);

        // The user id is the last tie-breaker so paging never shows a worker twice.
        var ordered = (sort ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "pricefrom" => workers.OrderBy(p => p.PriceFrom).ThenBy(p => p.DisplayName).ThenBy(p => p.UserId),
            "name" => workers.OrderBy(p => p.DisplayName).ThenBy(p => p.UserId),
            _ => workers.OrderByDescending(p => p.RatingAvg)
                .ThenByDescending(p => p.RatingCount)
                .ThenBy(p => p.DisplayName)
                .ThenBy(p => p.UserId)
        };

        var rows = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.UserId,
                p.DisplayName,
                p.RatingAvg,
                p.RatingCount,
                p.PriceFrom,
                p.YearsExperience,
                HasPhoto = p.PhotoPath != null && p.PhotoPath != "",
                Categories = p.Categories
                    .Where(c => c.Category.IsActive)
                    .OrderBy(c => c.Category.SortOrder)
                    .Select(c => new { c.Category.Id, c.Category.NameAr, c.Category.NameEn, c.Category.IconName })
                    .ToList(),
                Areas = p.Areas
                    .OrderBy(a => a.Area.SortOrder)
                    .Select(a => new { a.Area.Id, a.Area.NameAr, a.Area.NameEn })
                    .ToList()
            })
            .ToListAsync(ct);

        var items = rows
            .Select(r => new WorkerListItemDto(
                r.UserId,
                r.DisplayName,
                r.Categories.Select(c => new CategoryRefDto(c.Id, c.NameAr, c.NameEn, c.IconName)).ToList(),
                r.Areas.Select(a => new AreaRefDto(a.Id, a.NameAr, a.NameEn)).ToList(),
                r.RatingAvg,
                r.RatingCount,
                r.PriceFrom,
                r.YearsExperience,
                r.HasPhoto))
            .ToList();

        return new WorkerPageDto(items, total);
    }

    public async Task<WorkerDetailDto> GetAsync(Guid workerId, CancellationToken ct)
    {
        var row = await _db.WorkerProfiles
            .AsNoTracking()
            .Where(p => p.UserId == workerId &&
                        p.VerificationStatus == VerificationStatus.Approved &&
                        p.User.IsActive)
            .Select(p => new
            {
                p.UserId,
                p.DisplayName,
                p.Bio,
                p.YearsExperience,
                p.PriceFrom,
                p.RatingAvg,
                p.RatingCount,
                HasPhoto = p.PhotoPath != null && p.PhotoPath != "",
                Categories = p.Categories
                    .Where(c => c.Category.IsActive)
                    .OrderBy(c => c.Category.SortOrder)
                    .Select(c => new { c.Category.Id, c.Category.NameAr, c.Category.NameEn, c.Category.IconName })
                    .ToList(),
                Areas = p.Areas
                    .OrderBy(a => a.Area.SortOrder)
                    .Select(a => new { a.Area.Id, a.Area.NameAr, a.Area.NameEn })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (row is null) throw new AppException(404, ErrorCodes.NotFound);

        var recent = await LoadReviewsAsync(workerId, 0, RecentReviewCount, ct);

        return new WorkerDetailDto(
            row.UserId,
            row.DisplayName,
            row.Bio,
            row.YearsExperience,
            row.PriceFrom,
            row.RatingAvg,
            row.RatingCount,
            row.Categories.Select(c => new CategoryRefDto(c.Id, c.NameAr, c.NameEn, c.IconName)).ToList(),
            row.Areas.Select(a => new AreaRefDto(a.Id, a.NameAr, a.NameEn)).ToList(),
            recent,
            row.HasPhoto);
    }

    public async Task<FileDownload> OpenPhotoAsync(Guid workerId, CancellationToken ct)
    {
        // Same visibility rule as the profile: a worker who is not approved and active does not exist here.
        var path = await _db.WorkerProfiles
            .AsNoTracking()
            .Where(p => p.UserId == workerId &&
                        p.VerificationStatus == VerificationStatus.Approved &&
                        p.User.IsActive)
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

    public async Task<ReviewPageDto> GetReviewsAsync(Guid workerId, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var visible = await _db.WorkerProfiles
            .AsNoTracking()
            .AnyAsync(p => p.UserId == workerId &&
                           p.VerificationStatus == VerificationStatus.Approved &&
                           p.User.IsActive, ct);
        if (!visible) throw new AppException(404, ErrorCodes.NotFound);

        var total = await _db.Reviews.CountAsync(r => r.WorkerId == workerId, ct);
        var items = await LoadReviewsAsync(workerId, (page - 1) * pageSize, pageSize, ct);
        return new ReviewPageDto(items, total);
    }

    private async Task<IReadOnlyList<ReviewItemDto>> LoadReviewsAsync(
        Guid workerId, int skip, int take, CancellationToken ct)
    {
        var rows = await _db.Reviews
            .AsNoTracking()
            .Where(r => r.WorkerId == workerId)
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip(skip)
            .Take(take)
            .Select(r => new { r.Id, r.Rating, r.Comment, CustomerName = r.Customer.FullName, r.CreatedAt })
            .ToListAsync(ct);

        return rows
            .Select(r => new ReviewItemDto(r.Id, r.Rating, r.Comment, NameFormat.Short(r.CustomerName), r.CreatedAt))
            .ToList();
    }
}
