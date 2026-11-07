using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Bookings;
using Sanayi.Application.Common;
using Sanayi.Application.Reviews;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// Reviews of completed bookings. The review, the worker's new rating and the notification are saved
/// in one database transaction, so a worker's average can never disagree with their reviews.
/// </summary>
public sealed class ReviewService : IReviewService
{
    private readonly SanayiDbContext _db;
    private readonly IClock _clock;
    private readonly IBookingService _bookings;

    public ReviewService(SanayiDbContext db, IClock clock, IBookingService bookings)
    {
        _db = db;
        _clock = clock;
        _bookings = bookings;
    }

    public async Task<BookingDetailDto> CreateAsync(
        Guid customerId, Guid bookingId, SaveReviewRequest request, CancellationToken ct)
    {
        var (rating, comment) = Validate(request);
        var booking = await LoadOwnBookingAsync(customerId, bookingId, ct);

        if (booking.Status != BookingStatus.Completed)
            throw AppException.Conflict(ErrorCodes.ReviewNotAllowed);

        if (booking.Review is not null)
            throw AppException.Conflict(ErrorCodes.ReviewAlreadyExists);

        var now = _clock.UtcNow;

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        _db.Reviews.Add(new Review
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            CustomerId = booking.CustomerId,
            WorkerId = booking.WorkerId,
            Rating = rating,
            Comment = comment,
            CreatedAt = now,
            UpdatedAt = now
        });

        _db.Notifications.Add(BookingNotifications.ReviewReceived(
            booking.WorkerId, booking.Id, NameFormat.Short(booking.Customer.FullName),
            rating, booking.Description, now));

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Two taps at the same time: the unique index on BookingId lets only one review through.
            throw AppException.Conflict(ErrorCodes.ReviewAlreadyExists);
        }

        await RatingStats.RecalculateAsync(_db, booking.WorkerId, ct);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return await _bookings.GetAsync(customerId, bookingId, ct);
    }

    public async Task<BookingDetailDto> UpdateAsync(
        Guid customerId, Guid bookingId, SaveReviewRequest request, CancellationToken ct)
    {
        var (rating, comment) = Validate(request);
        var booking = await LoadOwnBookingAsync(customerId, bookingId, ct);

        var review = booking.Review ?? throw new AppException(404, ErrorCodes.NotFound);

        var now = _clock.UtcNow;
        if (!ReviewRules.CanEdit(review.CreatedAt, now))
            throw AppException.Conflict(ErrorCodes.ReviewEditExpired);

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        review.Rating = rating;
        review.Comment = comment;
        review.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        await RatingStats.RecalculateAsync(_db, booking.WorkerId, ct);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return await _bookings.GetAsync(customerId, bookingId, ct);
    }

    // ---------------------------------------------------------------- helpers

    private static (int Rating, string? Comment) Validate(SaveReviewRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Rating is null) errors["rating"] = new[] { "required" };
        else if (!ReviewRules.IsValidRating(request.Rating)) errors["rating"] = new[] { "invalid" };

        var comment = request.Comment?.Trim();
        if (string.IsNullOrEmpty(comment)) comment = null;
        else if (comment.Length > ReviewRules.MaxCommentLength) errors["comment"] = new[] { "too_long" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        return (request.Rating!.Value, comment);
    }

    /// <summary>
    /// The booking, only for its own customer. The worker of the booking gets 403 and anyone else 404,
    /// so the existence of a booking is never leaked.
    /// </summary>
    private async Task<Booking> LoadOwnBookingAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await _db.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct);

        if (booking is null) throw new AppException(404, ErrorCodes.NotFound);

        if (booking.CustomerId != userId)
        {
            if (booking.WorkerId == userId) throw AppException.Forbidden();
            throw new AppException(404, ErrorCodes.NotFound);
        }

        if (!booking.Customer.IsActive) throw AppException.Forbidden();
        return booking;
    }
}

/// <summary>Keeps <c>WorkerProfile.RatingAvg</c> and <c>RatingCount</c> equal to the worker's reviews.</summary>
internal static class RatingStats
{
    /// <summary>Reads the saved reviews and updates the profile. The caller saves, inside its transaction.</summary>
    public static async Task RecalculateAsync(SanayiDbContext db, Guid workerId, CancellationToken ct)
    {
        var profile = await db.WorkerProfiles.FirstOrDefaultAsync(p => p.UserId == workerId, ct);
        if (profile is null) return;

        var ratings = await db.Reviews
            .Where(r => r.WorkerId == workerId)
            .Select(r => r.Rating)
            .ToListAsync(ct);

        profile.RatingCount = ratings.Count;
        profile.RatingAvg = ReviewRules.Average(ratings);
    }
}
