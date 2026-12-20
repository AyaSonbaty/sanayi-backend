using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Application.Bookings;

namespace Sanayi.Api.Controllers;

/// <summary>What a customer sees of workers: search, public profile, reviews. Approved workers only.</summary>
[ApiController]
[Route("api/v1/workers")]
[Authorize(Roles = "Customer")]
public class WorkersController : FileServingControllerBase
{
    private readonly IDiscoveryService _discovery;

    public WorkersController(IDiscoveryService discovery) => _discovery = discovery;

    /// <summary>sort: rating (default), priceFrom or name. minRating: 0 to 5.</summary>
    [HttpGet]
    public async Task<ActionResult<WorkerPageDto>> Search(
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? areaId,
        [FromQuery] string? q,
        [FromQuery] string? sort,
        [FromQuery] decimal? minRating,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _discovery.SearchAsync(categoryId, areaId, q, sort, minRating, page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkerDetailDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _discovery.GetAsync(id, ct));

    /// <summary>The worker's profile photo (approved workers only). The app sends its token, so it is never public.</summary>
    [HttpGet("{id:guid}/photo")]
    public async Task<IActionResult> Photo(Guid id, CancellationToken ct) =>
        ServeFile(await _discovery.OpenPhotoAsync(id, ct));

    [HttpGet("{id:guid}/reviews")]
    public async Task<ActionResult<ReviewPageDto>> Reviews(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _discovery.GetReviewsAsync(id, page, pageSize, ct));
}
