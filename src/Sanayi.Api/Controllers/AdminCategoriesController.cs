using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Application.Catalog;

namespace Sanayi.Api.Controllers;

/// <summary>Add, rename and switch categories on or off (admin only).</summary>
[ApiController]
[Route("api/v1/admin/categories")]
[Authorize(Roles = "Admin")]
public class AdminCategoriesController : ControllerBase
{
    private readonly IAdminCategoryService _categories;

    public AdminCategoriesController(IAdminCategoryService categories) => _categories = categories;

    /// <summary>All categories in display order, inactive ones included.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminCategoryDto>>> List(CancellationToken ct) =>
        Ok(await _categories.ListAsync(ct));

    [HttpPost]
    public async Task<ActionResult<AdminCategoryDto>> Create(SaveCategoryRequest request, CancellationToken ct)
    {
        var category = await _categories.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, category);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AdminCategoryDto>> Update(
        Guid id, SaveCategoryRequest request, CancellationToken ct) =>
        Ok(await _categories.UpdateAsync(id, request, ct));

    [HttpPatch("{id:guid}/active")]
    public async Task<ActionResult<AdminCategoryDto>> SetActive(
        Guid id, SetActiveRequest request, CancellationToken ct) =>
        Ok(await _categories.SetActiveAsync(id, request, ct));
}
