using Sanayi.Application.Workers;

namespace Sanayi.Application.Bookings;

/// <summary>
/// Photos of the problem on a booking request. The customer adds up to 3 while the booking is still Pending;
/// the customer and the worker of that booking can open them. Anyone else gets 404.
/// </summary>
public interface IBookingPhotoService
{
    /// <summary>
    /// 413 file_too_large (over 5 MB), 400 file_type_invalid (JPG or PNG only), 409 booking_photo_limit (already 3),
    /// 409 booking_invalid_transition (the booking is not Pending any more), 403 for the worker of the booking.
    /// </summary>
    Task<BookingPhotoDto> AddAsync(
        Guid customerId, Guid bookingId, string fileName, byte[] content, CancellationToken ct);

    Task<FileDownload> OpenAsync(Guid userId, Guid bookingId, Guid photoId, CancellationToken ct);
}
