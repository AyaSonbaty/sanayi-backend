using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Api.Extensions;
using Sanayi.Api.Requests;
using Sanayi.Application.Bookings;
using Sanayi.Application.Common;
using Sanayi.Application.Files;

namespace Sanayi.Api.Controllers;

/// <summary>
/// Photos of the problem on a booking request. The customer uploads (up to 3, while the request is Pending);
/// the customer and the worker of the booking can open them. The files are never public.
/// </summary>
[ApiController]
[Route("api/v1/bookings/{bookingId:guid}/photos")]
[Authorize(Roles = "Customer,Worker")]
public class BookingPhotosController : FileServingControllerBase
{
    // A 5 MB file plus the multipart envelope. Anything bigger is refused before it is read.
    private const long RequestLimit = 6 * 1024 * 1024;

    private readonly IBookingPhotoService _photos;

    public BookingPhotosController(IBookingPhotoService photos) => _photos = photos;

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(RequestLimit)]
    public async Task<ActionResult<BookingPhotoDto>> Upload(
        Guid bookingId, [FromForm] UploadPhotoForm form, CancellationToken ct)
    {
        var (name, content) = await ReadAsync(form.File, ct);
        var photo = await _photos.AddAsync(User.GetUserId(), bookingId, name, content, ct);
        return StatusCode(StatusCodes.Status201Created, photo);
    }

    [HttpGet("{photoId:guid}")]
    public async Task<IActionResult> Get(Guid bookingId, Guid photoId, CancellationToken ct) =>
        ServeFile(await _photos.OpenAsync(User.GetUserId(), bookingId, photoId, ct));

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
