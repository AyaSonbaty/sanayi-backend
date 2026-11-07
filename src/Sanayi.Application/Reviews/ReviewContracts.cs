using Sanayi.Application.Bookings;

namespace Sanayi.Application.Reviews;

/// <summary>
/// Body of POST and PUT /bookings/{id}/review. Both fields are nullable on purpose, so a missing
/// rating becomes a clean 400 with <c>errors: { rating: ["required"] }</c>.
/// </summary>
public sealed record SaveReviewRequest(int? Rating, string? Comment);

/// <summary>The review rules in one place, so the service, the booking actions and the tests agree.</summary>
public static class ReviewRules
{
    public const int MinRating = 1;
    public const int MaxRating = 5;

    /// <summary>The comment column holds 300 characters (see the data model in the backend spec).</summary>
    public const int MaxCommentLength = 300;

    /// <summary>A review can be edited for 7 days after it was first sent.</summary>
    public static readonly TimeSpan EditWindow = TimeSpan.FromDays(7);

    public static bool IsValidRating(int? rating) => rating is >= MinRating and <= MaxRating;

    public static DateTime EditableUntil(DateTime createdAt) => createdAt + EditWindow;

    public static bool CanEdit(DateTime createdAt, DateTime now) => now <= EditableUntil(createdAt);

    /// <summary>Whole days left for editing, rounded up ("1 day left" until the very last minute). 0 once expired.</summary>
    public static int DaysLeft(DateTime createdAt, DateTime now)
    {
        var left = EditableUntil(createdAt) - now;
        return left <= TimeSpan.Zero ? 0 : (int)Math.Ceiling(left.TotalDays);
    }

    /// <summary>The worker's average rating, rounded to 2 decimals. 0 when there are no reviews.</summary>
    public static decimal Average(IReadOnlyCollection<int> ratings) =>
        ratings.Count == 0
            ? 0m
            : Math.Round((decimal)ratings.Average(), 2, MidpointRounding.AwayFromZero);
}

/// <summary>
/// One review per completed booking, written by its customer. Both calls answer with the
/// refreshed booking, so the app swaps its screen state without a second request.
/// </summary>
public interface IReviewService
{
    /// <summary>
    /// 404 for a booking that is not the caller's. 409 <c>review_not_allowed</c> unless the booking is
    /// Completed, 409 <c>review_already_exists</c> for a second review.
    /// </summary>
    Task<BookingDetailDto> CreateAsync(Guid customerId, Guid bookingId, SaveReviewRequest request, CancellationToken ct);

    /// <summary>404 when there is no review yet, 409 <c>review_edit_expired</c> after the 7 days.</summary>
    Task<BookingDetailDto> UpdateAsync(Guid customerId, Guid bookingId, SaveReviewRequest request, CancellationToken ct);
}
