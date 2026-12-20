namespace Sanayi.Application.Bookings;

// ------------------------------------------------------------------ catalog refs

public sealed record CategoryRefDto(Guid Id, string NameAr, string NameEn, string IconName);

public sealed record AreaRefDto(Guid Id, string NameAr, string NameEn);

// -------------------------------------------------------------------- discovery

/// <summary>One card in the search results and the home screen (approved workers only).</summary>
public sealed record WorkerListItemDto(
    Guid Id,
    string DisplayName,
    IReadOnlyList<CategoryRefDto> Categories,
    IReadOnlyList<AreaRefDto> Areas,
    decimal RatingAvg,
    int RatingCount,
    int PriceFrom,
    int YearsExperience,
    bool HasPhoto);

public sealed record WorkerPageDto(IReadOnlyList<WorkerListItemDto> Items, int Total);

public sealed record ReviewItemDto(
    Guid Id,
    int Rating,
    string? Comment,
    string CustomerName,
    DateTime CreatedAt);

public sealed record ReviewPageDto(IReadOnlyList<ReviewItemDto> Items, int Total);

/// <summary>The public worker profile. Phone and address are never part of it.</summary>
public sealed record WorkerDetailDto(
    Guid Id,
    string DisplayName,
    string? Bio,
    int YearsExperience,
    int PriceFrom,
    decimal RatingAvg,
    int RatingCount,
    IReadOnlyList<CategoryRefDto> Categories,
    IReadOnlyList<AreaRefDto> Areas,
    IReadOnlyList<ReviewItemDto> RecentReviews,
    bool HasPhoto);

// -------------------------------------------------------------------- bookings

/// <summary>
/// Everything is nullable on purpose: a missing field becomes a clean 400 with
/// <c>errors: { field: ["required"] }</c> instead of a model-binding failure.
/// RequestedAt is a UTC instant (the app converts the picked Cairo date and time).
/// </summary>
public sealed record CreateBookingRequest(
    Guid? WorkerId,
    Guid? CategoryId,
    Guid? AreaId,
    string? Address,
    string? Description,
    DateTime? RequestedAt);

/// <summary>Body of reject and cancel. The reason rules differ per transition (see BookingService).</summary>
public sealed record ReasonRequest(string? Reason);

public sealed record ReportRequest(string? Message);

/// <summary>Row of the bookings list. Names are the other side's: the worker for a customer and the other way round.</summary>
public sealed record BookingListItemDto(
    Guid Id,
    string Status,
    Guid CategoryId,
    string CategoryNameAr,
    string CategoryNameEn,
    string CategoryIcon,
    string Description,
    string CounterpartName,
    int PriceFrom,
    Guid AreaId,
    string AreaNameAr,
    string AreaNameEn,
    DateTime RequestedAt,
    DateTime CreatedAt,
    DateTime? AcceptedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    bool ContactLocked);

public sealed record BookingPageDto(IReadOnlyList<BookingListItemDto> Items, int Total);

/// <summary>The other side of the booking. Phone is null while the contact is locked.</summary>
public sealed record BookingPartyDto(Guid Id, string Name, string? Phone);

/// <summary>One step of the booking timeline. ActorRole is "Customer" or "Worker".</summary>
public sealed record BookingEventDto(
    string Type,
    string ActorRole,
    string ActorName,
    string? Note,
    DateTime CreatedAt);

/// <summary>
/// The review of a booking. It can be edited until <c>EditableUntil</c> (7 days after it was sent);
/// <c>EditDaysLeft</c> is that time left in whole days, counted by the server, 0 once it has passed.
/// </summary>
public sealed record BookingReviewDto(
    Guid Id,
    int Rating,
    string? Comment,
    string CustomerName,
    DateTime CreatedAt,
    DateTime EditableUntil,
    int EditDaysLeft);

/// <summary>A photo of the problem attached by the customer. The bytes come from GET /bookings/{id}/photos/{photoId}.</summary>
public sealed record BookingPhotoDto(Guid Id, string Name, string ContentType, int SizeBytes);

/// <summary>
/// Full booking with timeline. <c>Actions</c> is what the signed-in side may do right now
/// (accept, reject, cancel, start, complete, report, review, editReview), so the app never guesses the state machine.
/// </summary>
public sealed record BookingDetailDto(
    Guid Id,
    string Status,
    string ViewerRole,
    Guid CategoryId,
    string CategoryNameAr,
    string CategoryNameEn,
    string CategoryIcon,
    string Description,
    Guid AreaId,
    string AreaNameAr,
    string AreaNameEn,
    string? Address,
    int PriceFrom,
    DateTime RequestedAt,
    DateTime CreatedAt,
    DateTime? AcceptedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    string? RejectReason,
    string? CancelReason,
    string? CancelledByRole,
    string? CancelledByName,
    bool ContactLocked,
    BookingPartyDto Counterpart,
    IReadOnlyList<string> Actions,
    IReadOnlyList<BookingEventDto> Events,
    BookingReviewDto? Review,
    IReadOnlyList<BookingPhotoDto> Photos);

// --------------------------------------------------------------- notifications

public sealed record NotificationDto(
    Guid Id,
    string Type,
    string Title,
    string Body,
    string? RefType,
    Guid? RefId,
    bool IsRead,
    DateTime CreatedAt);

public sealed record NotificationPageDto(IReadOnlyList<NotificationDto> Items, int Total, int UnreadCount);

public sealed record UnreadCountDto(int Count);
