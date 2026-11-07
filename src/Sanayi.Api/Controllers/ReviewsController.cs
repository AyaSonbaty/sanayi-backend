using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Api.Extensions;
using Sanayi.Application.Bookings;
using Sanayi.Application.Reviews;

namespace Sanayi.Api.Controllers;

/// <summary>
/// The review of a booking: sent once by its customer after the work is done, editable for 7 days.
/// Both calls answer with the refreshed booking (its <c>review</c> and <c>actions</c> included).
/// </summary>
[ApiController]
[Route("api/v1/bookings/{id:guid}/review")]
[Authorize(Roles = "Customer")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviews;

    public ReviewsController(IReviewService reviews) => _reviews = reviews;

    [HttpPost]
    public async Task<ActionResult<BookingDetailDto>> Create(
        Guid id, SaveReviewRequest request, CancellationToken ct)
    {
        var detail = await _reviews.CreateAsync(User.GetUserId(), id, request, ct);
        return StatusCode(StatusCodes.Status201Created, detail);
    }

    [HttpPut]
    public async Task<ActionResult<BookingDetailDto>> Update(
        Guid id, SaveReviewRequest request, CancellationToken ct) =>
        Ok(await _reviews.UpdateAsync(User.GetUserId(), id, request, ct));
}
