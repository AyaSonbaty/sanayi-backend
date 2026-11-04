using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Api.Extensions;
using Sanayi.Api.Requests;
using Sanayi.Application.Common;
using Sanayi.Application.Files;
using Sanayi.Application.Workers;

namespace Sanayi.Api.Controllers;

[ApiController]
[Route("api/v1/worker")]
[Authorize(Roles = "Worker")]
public class WorkerController : FileServingControllerBase
{
    // A 5 MB file plus the multipart envelope. Anything bigger is refused before it is read.
    private const long RequestLimit = 6 * 1024 * 1024;

    private readonly IWorkerProfileService _profiles;
    private readonly IWorkerDocumentService _documents;
    private readonly IVerificationService _verification;

    public WorkerController(
        IWorkerProfileService profiles,
        IWorkerDocumentService documents,
        IVerificationService verification)
    {
        _profiles = profiles;
        _documents = documents;
        _verification = verification;
    }

    // ---------------------------------------------------------------- profile

    [HttpGet("profile")]
    public async Task<ActionResult<WorkerProfileDto>> GetProfile(CancellationToken ct) =>
        Ok(await _profiles.GetAsync(User.GetUserId(), ct));

    [HttpPut("profile")]
    public async Task<ActionResult<WorkerProfileDto>> UpdateProfile(
        UpdateWorkerProfileRequest request, CancellationToken ct) =>
        Ok(await _profiles.UpdateAsync(User.GetUserId(), request, ct));

    [HttpPut("categories")]
    public async Task<ActionResult<WorkerProfileDto>> SetCategories(
        SetCategoriesRequest request, CancellationToken ct) =>
        Ok(await _profiles.SetCategoriesAsync(User.GetUserId(), request, ct));

    [HttpPut("areas")]
    public async Task<ActionResult<WorkerProfileDto>> SetAreas(
        SetAreasRequest request, CancellationToken ct) =>
        Ok(await _profiles.SetAreasAsync(User.GetUserId(), request, ct));

    // ------------------------------------------------------------------ photo

    [HttpPost("photo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(RequestLimit)]
    public async Task<ActionResult<PhotoResultDto>> UploadPhoto(
        [FromForm] UploadPhotoForm form, CancellationToken ct)
    {
        var (name, content) = await ReadAsync(form.File, ct);
        return Ok(await _documents.SetPhotoAsync(User.GetUserId(), name, content, ct));
    }

    [HttpGet("photo")]
    public async Task<IActionResult> GetPhoto(CancellationToken ct) =>
        ServeFile(await _documents.OpenPhotoAsync(User.GetUserId(), ct));

    // -------------------------------------------------------------- documents

    [HttpPost("documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(RequestLimit)]
    public async Task<ActionResult<WorkerDocumentDto>> UploadDocument(
        [FromForm] UploadDocumentForm form, CancellationToken ct)
    {
        var (name, content) = await ReadAsync(form.File, ct);
        var document = await _documents.UploadDocumentAsync(User.GetUserId(), form.Type, name, content, ct);
        return StatusCode(StatusCodes.Status201Created, document);
    }

    [HttpDelete("documents/{id:guid}")]
    public async Task<IActionResult> DeleteDocument(Guid id, CancellationToken ct)
    {
        await _documents.DeleteDocumentAsync(User.GetUserId(), id, ct);
        return NoContent();
    }

    [HttpGet("documents/{id:guid}/file")]
    public async Task<IActionResult> GetDocumentFile(Guid id, CancellationToken ct) =>
        ServeFile(await _documents.OpenDocumentAsync(User.GetUserId(), id, ct));

    // ----------------------------------------------------------- verification

    [HttpGet("verification")]
    public async Task<ActionResult<WorkerVerificationDto>> GetVerification(CancellationToken ct) =>
        Ok(await _verification.GetAsync(User.GetUserId(), ct));

    [HttpPost("verification/submit")]
    public async Task<ActionResult<WorkerVerificationDto>> Submit(CancellationToken ct) =>
        Ok(await _verification.SubmitAsync(User.GetUserId(), ct));

    [HttpPost("verification/resubmit")]
    public async Task<ActionResult<WorkerVerificationDto>> Resubmit(CancellationToken ct) =>
        Ok(await _verification.ResubmitAsync(User.GetUserId(), ct));

    [HttpGet("dashboard")]
    public async Task<ActionResult<WorkerDashboardDto>> GetDashboard(CancellationToken ct) =>
        Ok(await _verification.GetDashboardAsync(User.GetUserId(), ct));

    // ---------------------------------------------------------------- helpers

    private static async Task<(string Name, byte[] Content)> ReadAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            throw AppException.Validation("file", "required");

        if (file.Length > FileInspector.MaxBytes)
            throw new AppException(413, ErrorCodes.FileTooLarge);

        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        return (file.FileName, buffer.ToArray());
    }
}
