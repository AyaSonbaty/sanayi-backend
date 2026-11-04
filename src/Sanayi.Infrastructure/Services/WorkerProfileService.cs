using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Common;
using Sanayi.Application.Workers;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed class WorkerProfileService : IWorkerProfileService
{
    private const int MaxNameLength = 100;
    private const int MaxBioLength = 300;
    private const int MaxYears = 60;
    private const int MaxPrice = 100_000;

    private readonly SanayiDbContext _db;

    public WorkerProfileService(SanayiDbContext db) => _db = db;

    // ------------------------------------------------------------------ read

    public async Task<WorkerProfileDto> GetAsync(Guid userId, CancellationToken ct)
    {
        var user = await LoadWorkerUserAsync(userId, ct);

        var profile = await _db.WorkerProfiles
            .AsNoTracking()
            .Include(p => p.Categories)
            .Include(p => p.Areas)
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        return ToDto(user, profile);
    }

    // ----------------------------------------------------------------- update

    public async Task<WorkerProfileDto> UpdateAsync(
        Guid userId, UpdateWorkerProfileRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();

        var displayName = request.DisplayName?.Trim() ?? string.Empty;
        if (displayName.Length == 0) errors["displayName"] = new[] { "required" };
        else if (displayName.Length > MaxNameLength) errors["displayName"] = new[] { "too_long" };

        var bio = request.Bio?.Trim();
        if (string.IsNullOrEmpty(bio)) bio = null;
        else if (bio.Length > MaxBioLength) errors["bio"] = new[] { "too_long" };

        if (request.YearsExperience is null or < 0 or > MaxYears)
            errors["yearsExperience"] = new[] { "invalid" };

        if (request.PriceFrom is null or <= 0 or > MaxPrice)
            errors["priceFrom"] = new[] { "invalid" };

        var phone = string.Empty;
        if (string.IsNullOrWhiteSpace(request.Phone)) errors["phone"] = new[] { "required" };
        else if (!PhoneNumber.TryNormalize(request.Phone, out phone)) errors["phone"] = new[] { "invalid" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        var (user, profile) = await LoadForEditAsync(userId, ct);

        profile.DisplayName = displayName;
        profile.Bio = bio;
        profile.YearsExperience = request.YearsExperience!.Value;
        profile.PriceFrom = request.PriceFrom!.Value;
        user.Phone = phone;

        await _db.SaveChangesAsync(ct);
        return ToDto(user, profile);
    }

    public async Task<WorkerProfileDto> SetCategoriesAsync(
        Guid userId, SetCategoriesRequest request, CancellationToken ct)
    {
        var ids = (request.CategoryIds ?? new List<Guid>()).Distinct().ToList();

        // Only active categories can be chosen.
        var validCount = await _db.Categories.CountAsync(c => ids.Contains(c.Id) && c.IsActive, ct);
        if (validCount != ids.Count)
            throw AppException.Validation("categoryIds", "invalid");

        var (user, profile) = await LoadForEditAsync(userId, ct);

        var existing = profile.Categories.Select(c => c.CategoryId).ToHashSet();
        var toRemove = profile.Categories.Where(c => !ids.Contains(c.CategoryId)).ToList();
        _db.WorkerCategories.RemoveRange(toRemove);
        foreach (var id in ids.Where(id => !existing.Contains(id)))
            profile.Categories.Add(new WorkerCategory { WorkerId = userId, CategoryId = id });

        await _db.SaveChangesAsync(ct);
        return ToDto(user, profile);
    }

    public async Task<WorkerProfileDto> SetAreasAsync(
        Guid userId, SetAreasRequest request, CancellationToken ct)
    {
        var ids = (request.AreaIds ?? new List<Guid>()).Distinct().ToList();

        var validCount = await _db.Areas.CountAsync(a => ids.Contains(a.Id), ct);
        if (validCount != ids.Count)
            throw AppException.Validation("areaIds", "invalid");

        var (user, profile) = await LoadForEditAsync(userId, ct);

        var existing = profile.Areas.Select(a => a.AreaId).ToHashSet();
        var toRemove = profile.Areas.Where(a => !ids.Contains(a.AreaId)).ToList();
        _db.WorkerAreas.RemoveRange(toRemove);
        foreach (var id in ids.Where(id => !existing.Contains(id)))
            profile.Areas.Add(new WorkerArea { WorkerId = userId, AreaId = id });

        await _db.SaveChangesAsync(ct);
        return ToDto(user, profile);
    }

    // ---------------------------------------------------------------- helpers

    private async Task<User> LoadWorkerUserAsync(Guid userId, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || !user.IsActive || user.Role != UserRole.Worker)
            throw AppException.Forbidden();
        return user;
    }

    /// <summary>
    /// Loads the worker and their profile for editing. A brand-new worker gets an empty draft profile.
    /// While the file is under review nothing can change, so the admin sees what was submitted.
    /// </summary>
    private async Task<(User User, WorkerProfile Profile)> LoadForEditAsync(Guid userId, CancellationToken ct)
    {
        var user = await LoadWorkerUserAsync(userId, ct);

        var profile = await _db.WorkerProfiles
            .Include(p => p.Categories)
            .Include(p => p.Areas)
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        if (profile is null)
        {
            profile = new WorkerProfile
            {
                UserId = userId,
                DisplayName = user.FullName,
                VerificationStatus = VerificationStatus.Draft
            };
            _db.WorkerProfiles.Add(profile);
        }

        if (profile.VerificationStatus == VerificationStatus.UnderReview)
            throw new AppException(409, ErrorCodes.ProfileLocked);

        return (user, profile);
    }

    private static WorkerProfileDto ToDto(User user, WorkerProfile? p)
    {
        if (p is null)
        {
            // A worker who has not started the onboarding yet: sensible defaults from the account.
            return new WorkerProfileDto(
                user.FullName, null, 0, 0, user.Phone,
                Array.Empty<Guid>(), Array.Empty<Guid>(),
                VerificationStatus.Draft.ToString(), false,
                null, null, null, null,
                Array.Empty<WorkerDocumentDto>());
        }

        return new WorkerProfileDto(
            p.DisplayName,
            p.Bio,
            p.YearsExperience,
            p.PriceFrom,
            user.Phone,
            p.Categories.Select(c => c.CategoryId).ToList(),
            p.Areas.Select(a => a.AreaId).ToList(),
            p.VerificationStatus.ToString(),
            !string.IsNullOrEmpty(p.PhotoPath),
            p.SubmittedAt,
            p.ReviewedAt,
            p.AdminNote,
            p.RejectionReason,
            p.Documents
                .OrderBy(d => d.UploadedAt)
                .Select(d => new WorkerDocumentDto(
                    d.Id, d.Type.ToString(), d.OriginalName, d.ContentType,
                    d.SizeBytes, d.Status.ToString(), d.Note, d.UploadedAt))
                .ToList());
    }
}
