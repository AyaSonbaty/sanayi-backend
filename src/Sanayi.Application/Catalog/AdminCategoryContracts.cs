namespace Sanayi.Application.Catalog;

/// <summary>A category as the admin sees it: inactive ones included, with the flags the screen needs.</summary>
public sealed record AdminCategoryDto(
    Guid Id,
    string NameAr,
    string NameEn,
    string IconName,
    bool IsBase,
    bool IsActive,
    int SortOrder);

/// <summary>
/// Body of create and edit. <c>NameEn</c> is optional (it defaults to the Arabic name).
/// <c>IconName</c> is required when creating; when editing it is ignored for base categories,
/// whose icons are fixed.
/// </summary>
public sealed record SaveCategoryRequest(string? NameAr, string? NameEn, string? IconName);

public sealed record SetActiveRequest(bool? IsActive);

public static class CategoryRules
{
    public const int MaxNameLength = 30;

    /// <summary>The eight icons the admin can pick for a new category (Material Symbols names).</summary>
    public static readonly IReadOnlyList<string> PickerIcons = new[]
    {
        "build", "handyman", "construction", "pest_control",
        "roofing", "window", "local_shipping", "yard"
    };

    public static bool IsPickerIcon(string? iconName) =>
        iconName is not null && PickerIcons.Contains(iconName);

    /// <summary>Trims and squeezes inner spaces: "  تركيب   ستائر " becomes "تركيب ستائر".</summary>
    public static string CleanName(string? input) =>
        string.Join(' ', (input ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The duplicate check: same name after cleaning, ignoring letter case.</summary>
    public static bool SameName(string? a, string? b) =>
        string.Equals(CleanName(a), CleanName(b), StringComparison.OrdinalIgnoreCase);
}

/// <summary>Add, rename and switch categories on or off. Inactive ones are hidden from customers.</summary>
public interface IAdminCategoryService
{
    /// <summary>Everything, in display order, inactive ones included.</summary>
    Task<IReadOnlyList<AdminCategoryDto>> ListAsync(CancellationToken ct);

    /// <summary>Field errors: <c>nameAr: required | too_long | taken</c>, <c>iconName: required | invalid</c>.</summary>
    Task<AdminCategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken ct);

    Task<AdminCategoryDto> UpdateAsync(Guid id, SaveCategoryRequest request, CancellationToken ct);

    /// <summary>Existing bookings and worker specialties are untouched; only visibility changes.</summary>
    Task<AdminCategoryDto> SetActiveAsync(Guid id, SetActiveRequest request, CancellationToken ct);
}
