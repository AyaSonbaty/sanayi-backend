using Sanayi.Application.Workers;

namespace Sanayi.Application.Bookings;

/// <summary>Search and public profiles of approved workers (customers only).</summary>
public interface IDiscoveryService
{
    /// <param name="sort">rating (default), priceFrom or name.</param>
    Task<WorkerPageDto> SearchAsync(
        Guid? categoryId,
        Guid? areaId,
        string? query,
        string? sort,
        decimal? minRating,
        int page,
        int pageSize,
        CancellationToken ct);

    /// <summary>404 for a worker who is not approved (the profile simply does not exist for customers).</summary>
    Task<WorkerDetailDto> GetAsync(Guid workerId, CancellationToken ct);

    /// <summary>The profile photo of an approved worker. 404 when the worker is not visible or has no photo.</summary>
    Task<FileDownload> OpenPhotoAsync(Guid workerId, CancellationToken ct);

    Task<ReviewPageDto> GetReviewsAsync(Guid workerId, int page, int pageSize, CancellationToken ct);
}

/// <summary>
/// The booking lifecycle. Every rule lives here, never in the app:
/// who may do what, which transition is valid, masking of phone and address.
/// </summary>
public interface IBookingService
{
    Task<BookingDetailDto> CreateAsync(Guid customerId, CreateBookingRequest request, CancellationToken ct);

    /// <param name="status">
    /// active, closed, or one status name (Pending, Accepted, InProgress, Completed, Rejected, Cancelled).
    /// Empty means everything.
    /// </param>
    Task<BookingPageDto> ListAsync(Guid userId, string? status, int page, int pageSize, CancellationToken ct);

    Task<BookingDetailDto> GetAsync(Guid userId, Guid bookingId, CancellationToken ct);

    Task<BookingDetailDto> AcceptAsync(Guid userId, Guid bookingId, CancellationToken ct);

    Task<BookingDetailDto> RejectAsync(Guid userId, Guid bookingId, string? reason, CancellationToken ct);

    Task<BookingDetailDto> CancelAsync(Guid userId, Guid bookingId, string? reason, CancellationToken ct);

    Task<BookingDetailDto> StartAsync(Guid userId, Guid bookingId, CancellationToken ct);

    Task<BookingDetailDto> CompleteAsync(Guid userId, Guid bookingId, CancellationToken ct);

    /// <summary>Allowed from InProgress only (cancelling is not). Notifies every admin.</summary>
    Task ReportAsync(Guid userId, Guid bookingId, string? message, CancellationToken ct);
}

public interface INotificationService
{
    Task<NotificationPageDto> ListAsync(Guid userId, int page, int pageSize, CancellationToken ct);

    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct);

    /// <summary>Idempotent. 404 when the notification belongs to someone else.</summary>
    Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct);

    Task MarkAllReadAsync(Guid userId, CancellationToken ct);
}
