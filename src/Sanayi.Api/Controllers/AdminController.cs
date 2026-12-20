using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Application.Workers;

namespace Sanayi.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : FileServingControllerBase
{
    private readonly IAdminVerificationService _admin;

    public AdminController(IAdminVerificationService admin) => _admin = admin;

    [HttpGet("dashboard")]
    public async Task<ActionResult<AdminDashboardDto>> Dashboard(CancellationToken ct) =>
        Ok(await _admin.GetDashboardAsync(ct));

    /// <summary>status: UnderReview (default), NeedsCorrection or Reviewed. q searches the worker's name.</summary>
    [HttpGet("verification")]
    public async Task<ActionResult<AdminQueuePage>> Queue(
        [FromQuery] string? status,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _admin.GetQueueAsync(status, q, page, pageSize, ct));

    [HttpGet("verification/{workerId:guid}")]
    public async Task<ActionResult<AdminWorkerFileDto>> GetFile(Guid workerId, CancellationToken ct) =>
        Ok(await _admin.GetFileAsync(workerId, ct));

    [HttpGet("verification/{workerId:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> GetDocument(Guid workerId, Guid documentId, CancellationToken ct) =>
        ServeFile(await _admin.OpenDocumentAsync(workerId, documentId, ct));

    [HttpGet("verification/{workerId:guid}/photo")]
    public async Task<IActionResult> GetPhoto(Guid workerId, CancellationToken ct) =>
        ServeFile(await _admin.OpenPhotoAsync(workerId, ct));

    [HttpPost("verification/{workerId:guid}/approve")]
    public async Task<ActionResult<AdminWorkerFileDto>> Approve(Guid workerId, CancellationToken ct) =>
        Ok(await _admin.ApproveAsync(workerId, ct));

    [HttpPost("verification/{workerId:guid}/request-correction")]
    public async Task<ActionResult<AdminWorkerFileDto>> RequestCorrection(
        Guid workerId, RequestCorrectionRequest request, CancellationToken ct) =>
        Ok(await _admin.RequestCorrectionAsync(workerId, request, ct));

    [HttpPost("verification/{workerId:guid}/reject")]
    public async Task<ActionResult<AdminWorkerFileDto>> Reject(
        Guid workerId, RejectRequest request, CancellationToken ct) =>
        Ok(await _admin.RejectAsync(workerId, request, ct));
}
