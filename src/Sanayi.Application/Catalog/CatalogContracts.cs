namespace Sanayi.Application.Catalog;

public sealed record CategoryDto(Guid Id, string NameAr, string NameEn, string IconName);

public sealed record AreaDto(Guid Id, string NameAr, string NameEn);

public interface ICatalogService
{
    /// <summary>Active categories only, in display order.</summary>
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct);

    Task<IReadOnlyList<AreaDto>> GetAreasAsync(CancellationToken ct);
}
