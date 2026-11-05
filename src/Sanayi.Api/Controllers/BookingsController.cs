using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Sanayi.Api.Extensions;
using Sanayi.Application.Bookings;

namespace Sanayi.Api.Controllers;

/// <summary>
/// Bookings for both sides. The role of the caller decides which bookings they see; the service
/// decides who may do what (a customer cannot accept, a worker cannot create), so these attributes
/// are only the first gate.
/// </summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize(Roles = "Customer,Worker")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookings;

    public BookingsController(IBookingService bookings) => _bookings = bookings;

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<BookingDetailDto>> Create(
        CreateBookingRequest request, CancellationToken ct)
    {
        var detail = await _bookings.CreateAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(Get), new { id = detail.Id }, detail);
    }

    /// <summary>status: active, closed, or one status name. Empty means all of the caller's bookings.</summary>
    [HttpGet]
    public async Task<ActionResult<BookingPageDto>> List(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _bookings.ListAsync(User.GetUserId(), status, page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BookingDetailDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _bookings.GetAsync(User.GetUserId(), id, ct));

    [HttpPost("{id:guid}/accept")]
    [Authorize(Roles = "Worker")]
    public async Task<ActionResult<BookingDetailDto>> Accept(Guid id, CancellationToken ct) =>
        Ok(await _bookings.AcceptAsync(User.GetUserId(), id, ct));

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "Worker")]
    public async Task<ActionResult<BookingDetailDto>> Reject(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReasonRequest? request,
        CancellationToken ct) =>
        Ok(await _bookings.RejectAsync(User.GetUserId(), id, request?.Reason, ct));

    /// <summary>Customer: optional reason while Pending. Either side: a reason is required once Accepted.</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<BookingDetailDto>> Cancel(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReasonRequest? request,
        CancellationToken ct) =>
        Ok(await _bookings.CancelAsync(User.GetUserId(), id, request?.Reason, ct));

    [HttpPost("{id:guid}/start")]
    [Authorize(Roles = "Worker")]
    public async Task<ActionResult<BookingDetailDto>> Start(Guid id, CancellationToken ct) =>
        Ok(await _bookings.StartAsync(User.GetUserId(), id, ct));

    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = "Worker")]
    public async Task<ActionResult<BookingDetailDto>> Complete(Guid id, CancellationToken ct) =>
        Ok(await _bookings.CompleteAsync(User.GetUserId(), id, ct));

    /// <summary>"Report a problem", only while the booking is InProgress.</summary>
    [HttpPost("{id:guid}/report")]
    public async Task<IActionResult> Report(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReportRequest? request,
        CancellationToken ct)
    {
        await _bookings.ReportAsync(User.GetUserId(), id, request?.Message, ct);
        return NoContent();
    }
}
