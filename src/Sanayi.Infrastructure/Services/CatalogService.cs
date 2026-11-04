using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Catalog;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed class CatalogService : ICatalogService
{
    private readonly SanayiDbContext _db;

    public CatalogService(SanayiDbContext db) => _db = db;

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct) =>
        await _db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryDto(c.Id, c.NameAr, c.NameEn, c.IconName))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AreaDto>> GetAreasAsync(CancellationToken ct) =>
        await _db.Areas
            .AsNoTracking()
            .OrderBy(a => a.SortOrder)
            .Select(a => new AreaDto(a.Id, a.NameAr, a.NameEn))
            .ToListAsync(ct);
}
