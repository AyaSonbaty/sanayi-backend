using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Catalog;
using Sanayi.Application.Common;
using Sanayi.Domain.Entities;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// Category management for the admin. Names are unique (ignoring letter case and extra spaces).
/// Base categories keep their fixed icon but can be renamed and switched off like any other.
/// Switching a category off only hides it for new work: bookings and worker specialties stay as they are.
/// </summary>
public sealed class AdminCategoryService : IAdminCategoryService
{
    private readonly SanayiDbContext _db;

    public AdminCategoryService(SanayiDbContext db) => _db = db;

    public async Task<IReadOnlyList<AdminCategoryDto>> ListAsync(CancellationToken ct)
    {
        var rows = await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.NameAr)
            .ToListAsync(ct);

        return rows.Select(ToDto).ToList();
    }

    public async Task<AdminCategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();

        var nameAr = ValidateName(request.NameAr, "nameAr", required: true, errors);
        var nameEn = ValidateName(request.NameEn, "nameEn", required: false, errors);

        var icon = request.IconName?.Trim() ?? string.Empty;
        if (icon.Length == 0) errors["iconName"] = new[] { "required" };
        else if (!CategoryRules.IsPickerIcon(icon)) errors["iconName"] = new[] { "invalid" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        var all = await _db.Categories.AsNoTracking().ToListAsync(ct);
        if (all.Any(c => CategoryRules.SameName(c.NameAr, nameAr)))
            throw AppException.Validation("nameAr", "taken");

        var category = new Category
        {
            Id = Guid.NewGuid(),
            NameAr = nameAr,
            NameEn = nameEn.Length == 0 ? nameAr : nameEn,
            IconName = icon,
            IsBase = false,
            IsActive = true,
            SortOrder = all.Count == 0 ? 1 : all.Max(c => c.SortOrder) + 1
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);
        return ToDto(category);
    }

    public async Task<AdminCategoryDto> UpdateAsync(Guid id, SaveCategoryRequest request, CancellationToken ct)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        var errors = new Dictionary<string, string[]>();

        var nameAr = ValidateName(request.NameAr, "nameAr", required: true, errors);
        var nameEn = ValidateName(request.NameEn, "nameEn", required: false, errors);

        // A base category's icon is fixed: whatever the app sends is ignored.
        string? newIcon = null;
        if (!category.IsBase)
        {
            var icon = request.IconName?.Trim() ?? string.Empty;
            if (icon.Length > 0)
            {
                if (CategoryRules.IsPickerIcon(icon) || icon == category.IconName) newIcon = icon;
                else errors["iconName"] = new[] { "invalid" };
            }
        }

        if (errors.Count > 0) throw AppException.Validation(errors);

        var others = await _db.Categories.AsNoTracking().Where(c => c.Id != id).ToListAsync(ct);
        if (others.Any(c => CategoryRules.SameName(c.NameAr, nameAr)))
            throw AppException.Validation("nameAr", "taken");

        // The English name follows the Arabic one only while it was never set apart from it.
        var englishFollowsArabic = CategoryRules.SameName(category.NameEn, category.NameAr);

        if (nameEn.Length > 0) category.NameEn = nameEn;
        else if (englishFollowsArabic) category.NameEn = nameAr;

        category.NameAr = nameAr;
        if (newIcon is not null) category.IconName = newIcon;

        await _db.SaveChangesAsync(ct);
        return ToDto(category);
    }

    public async Task<AdminCategoryDto> SetActiveAsync(Guid id, SetActiveRequest request, CancellationToken ct)
    {
        if (request.IsActive is null) throw AppException.Validation("isActive", "required");

        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        category.IsActive = request.IsActive.Value;
        await _db.SaveChangesAsync(ct);
        return ToDto(category);
    }

    // ---------------------------------------------------------------- helpers

    private static string ValidateName(
        string? raw, string field, bool required, Dictionary<string, string[]> errors)
    {
        var name = CategoryRules.CleanName(raw);

        if (name.Length == 0)
        {
            if (required) errors[field] = new[] { "required" };
        }
        else if (name.Length > CategoryRules.MaxNameLength)
        {
            errors[field] = new[] { "too_long" };
        }

        return name;
    }

    private static AdminCategoryDto ToDto(Category c) =>
        new(c.Id, c.NameAr, c.NameEn, c.IconName, c.IsBase, c.IsActive, c.SortOrder);
}
