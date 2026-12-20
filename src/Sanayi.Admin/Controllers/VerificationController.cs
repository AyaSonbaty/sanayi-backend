using Microsoft.AspNetCore.Mvc;
using Sanayi.Admin.Models;
using Sanayi.Admin.Services;

namespace Sanayi.Admin.Controllers;

public class VerificationController : AdminController
{
    private static readonly string[] Statuses = { "UnderReview", "NeedsCorrection", "Reviewed" };

    // Only formats a browser can show safely inline; anything else is served as a download.
    private static readonly string[] InlineImages = { "image/jpeg", "image/png", "image/webp", "image/gif" };

    public VerificationController(ApiClient api) : base(api)
    {
    }

    public async Task<IActionResult> Index(string? status, string? q, int page = 1, CancellationToken ct = default)
    {
        status = status != null && Statuses.Contains(status) ? status : "UnderReview";
        page = Math.Max(1, page);

        var res = await Api.GetQueueAsync(status, q, page, PageSize, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        var vm = new QueueViewModel { Status = status, Q = q, PageNumber = page };
        if (res.Ok && res.Data != null)
        {
            vm.Page = res.Data;
            vm.TotalPages = TotalPages(res.Data.Total, PageSize);
        }
        else
        {
            vm.LoadError = ErrorMessages.For(res);
        }

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var res = await Api.GetWorkerFileAsync(id, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (!res.Ok || res.Data == null)
        {
            FlashError(res);
            return RedirectToAction(nameof(Index));
        }

        return View(new WorkerFileViewModel { File = res.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var res = await Api.ApproveAsync(id, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (res.Ok)
        {
            Flash("تم توثيق الصنايعي. أصبح ظاهرًا للعملاء في البحث.");
        }
        else
        {
            FlashError(res);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RequestCorrection(Guid id, CorrectionForm form, CancellationToken ct)
    {
        var note = Clean(form.Note, 200);
        var docs = form.Docs
            .Where(d => d.Selected)
            .Select(d => new CorrectionDocBody(d.Id, Clean(d.Note, 200)))
            .ToList();

        if (note == null && docs.Count == 0)
        {
            TempData["err"] = "اكتب ملاحظة عامة أو اختر مستندًا واحدًا على الأقل لطلب إعادة رفعه.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var res = await Api.RequestCorrectionAsync(id, new CorrectionBody(note, docs), ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (res.Ok)
        {
            Flash("تم إرسال طلب التعديل للصنايعي.");
        }
        else
        {
            FlashError(res);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Reject(Guid id, string? reason, CancellationToken ct)
    {
        var text = Clean(reason, 500);
        if (text == null)
        {
            TempData["err"] = "اكتب سبب الرفض.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var res = await Api.RejectAsync(id, text, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (res.Ok)
        {
            Flash("تم رفض الطلب.");
        }
        else
        {
            FlashError(res);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>
    /// The API protects documents with the admin's Bearer token, so the browser cannot open them
    /// directly. We fetch the bytes here and stream them back (same session cookie).
    /// </summary>
    [HttpGet("Verification/Photo/{id:guid}")]
    public async Task<IActionResult> Photo(Guid id, CancellationToken ct = default)
    {
        var res = await Api.GetWorkerPhotoAsync(id, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (!res.Ok || res.Data == null)
        {
            return NotFound();
        }

        var type = res.Data.ContentType.ToLowerInvariant();
        if (!InlineImages.Contains(type))
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'";
        return File(res.Data.Bytes, type);
    }

    [HttpGet("Verification/Document/{id:guid}/{docId:guid}")]
    public async Task<IActionResult> Document(Guid id, Guid docId, bool download = false, CancellationToken ct = default)
    {
        var res = await Api.GetDocumentAsync(id, docId, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (!res.Ok || res.Data == null)
        {
            return NotFound();
        }

        var type = res.Data.ContentType.ToLowerInvariant();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";

        if (!download && InlineImages.Contains(type))
        {
            Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'";
            return File(res.Data.Bytes, type);
        }

        if (!download && type == "application/pdf")
        {
            return File(res.Data.Bytes, type);
        }

        return File(res.Data.Bytes, "application/octet-stream", "document-" + docId.ToString("N")[..8]);
    }

    private static string? Clean(string? value, int max)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        return text.Length > max ? text[..max] : text;
    }
}
