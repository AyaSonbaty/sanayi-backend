using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Application.Admin;

namespace Sanayi.Api.Controllers;

/// <summary>Reports of problems and suspending or restoring accounts.</summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "Admin")]
public class AdminModerationController : ControllerBase
{
    private readonly IAdminModerationService _moderation;

    public AdminModerationController(IAdminModerationService moderation) => _moderation = moderation;

    /// <summary>Newest first. pageSize is capped at 50.</summary>
    [HttpGet("reports")]
    public async Task<ActionResult<AdminReportPage>> Reports(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _moderation.GetReportsAsync(page, pageSize, ct));

    [HttpPost("users/{userId:guid}/suspend")]
    public async Task<IActionResult> Suspend(Guid userId, CancellationToken ct)
    {
        await _moderation.SuspendAsync(userId, ct);
        return NoContent();
    }

    [HttpPost("users/{userId:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid userId, CancellationToken ct)
    {
        await _moderation.ReactivateAsync(userId, ct);
        return NoContent();
    }
}
