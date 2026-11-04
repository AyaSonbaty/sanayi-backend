using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Application.Catalog;

namespace Sanayi.Api.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public class CatalogController : ControllerBase
{
    private readonly ICatalogService _catalog;

    public CatalogController(ICatalogService catalog) => _catalog = catalog;

    /// <summary>Active categories (the app picks NameAr or NameEn from the language).</summary>
    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> Categories(CancellationToken ct) =>
        Ok(await _catalog.GetCategoriesAsync(ct));

    [HttpGet("areas")]
    public async Task<ActionResult<IReadOnlyList<AreaDto>>> Areas(CancellationToken ct) =>
        Ok(await _catalog.GetAreasAsync(ct));
}
