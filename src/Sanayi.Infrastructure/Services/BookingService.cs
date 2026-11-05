using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Bookings;
using Sanayi.Application.Common;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// The booking lifecycle and its rules (see the table in the backend spec, section 3).
/// Events and notifications are written in the same SaveChanges as the status change,
/// so they commit (or fail) together. RowVersion makes two simultaneous taps safe:
/// the second one fails the save and becomes 409 booking_invalid_transition.
/// </summary>
public sealed class BookingService : IBookingService
{
    private const int MaxAddress = 300;
    private const int MaxDescription = 500;
    private const int MaxReason = 300;
    private const int MaxReport = 500;
    private const int MaxPageSize = 50;

    private const string CustomerRole = "Customer";
    private const string WorkerRole = "Worker";

    private readonly SanayiDbContext _db;
    private readonly IClock _clock;

    public BookingService(SanayiDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    // ----------------------------------------------------------------- create

    public async Task<BookingDetailDto> CreateAsync(
        Guid customerId, CreateBookingRequest request, CancellationToken ct)
    {
        var customer = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == customerId, ct);
        if (customer is null || !customer.IsActive || customer.Role != UserRole.Customer)
            throw AppException.Forbidden();

        var now = _clock.UtcNow;
        var address = request.Address?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;

        var errors = new Dictionary<string, string[]>();
        if (request.WorkerId is null) errors["workerId"] = new[] { "required" };
        if (request.CategoryId is null) errors["categoryId"] = new[] { "required" };
        if (request.AreaId is null) errors["areaId"] = new[] { "required" };

        if (address.Length == 0) errors["address"] = new[] { "required" };
        else if (address.Length > MaxAddress) errors["address"] = new[] { "too_long" };

        if (description.Length == 0) errors["description"] = new[] { "required" };
        else if (description.Length > MaxDescription) errors["description"] = new[] { "too_long" };

        DateTime requestedAt = default;
        if (request.RequestedAt is null) errors["requestedAt"] = new[] { "required" };
        else
        {
            requestedAt = ToUtc(request.RequestedAt.Value);
            if (requestedAt < now) errors["requestedAt"] = new[] { "past" };
        }

        if (errors.Count > 0) throw AppException.Validation(errors);

        var workerId = request.WorkerId!.Value;
        var categoryId = request.CategoryId!.Value;
        var areaId = request.AreaId!.Value;

        // Only an approved, active worker can receive a booking.
        var worker = await _db.WorkerProfiles
            .AsNoTracking()
            .Include(p => p.User)
            .Include(p => p.Categories)
            .Include(p => p.Areas)
            .FirstOrDefaultAsync(p => p.UserId == workerId, ct);

        if (worker is null ||
            worker.VerificationStatus != VerificationStatus.Approved ||
            !worker.User.IsActive)
            throw AppException.Conflict(ErrorCodes.WorkerNotAvailable);

        // The category must be active and one of this worker's specialties.
        var category = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == categoryId, ct);
        if (category is null || !category.IsActive || worker.Categories.All(c => c.CategoryId != categoryId))
            throw AppException.Validation("categoryId", "invalid");

        // The area must be one the worker serves (this also proves the area exists).
        if (worker.Areas.All(a => a.AreaId != areaId))
            throw AppException.Validation("areaId", "invalid");

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            WorkerId = workerId,
            CategoryId = categoryId,
            AreaId = areaId,
            Address = address,
            Description = description,
            RequestedAt = requestedAt,
            Status = BookingStatus.Pending,
            CreatedAt = now
        };

        _db.Bookings.Add(booking);
        _db.BookingEvents.Add(NewEvent(booking.Id, BookingEventType.Created, customerId, null, now));
        _db.Notifications.Add(BookingNotifications.Created(workerId, booking.Id, customer.FullName, description, now));
        await SaveAsync(ct);

        return await GetAsync(customerId, booking.Id, ct);
    }

    // ------------------------------------------------------------------- read

    public async Task<BookingPageDto> ListAsync(
        Guid userId, string? status, int page, int pageSize, CancellationToken ct)
    {
        var account = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Role, u.IsActive })
            .FirstOrDefaultAsync(ct);

        if (account is null || !account.IsActive) throw AppException.Forbidden();

        string role;
        if (account.Role == UserRole.Customer) role = CustomerRole;
        else if (account.Role == UserRole.Worker) role = WorkerRole;
        else throw AppException.Forbidden(); // admins have no bookings of their own

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.Bookings.AsNoTracking().AsQueryable();
        query = role == CustomerRole
            ? query.Where(b => b.CustomerId == userId)
            : query.Where(b => b.WorkerId == userId);

        var filter = (status ?? string.Empty).Trim();
        IOrderedQueryable<Booking> ordered;

        if (filter.Length == 0)
        {
            ordered = query.OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Id);
        }
        else if (string.Equals(filter, "active", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(b =>
                b.Status == BookingStatus.Pending ||
                b.Status == BookingStatus.Accepted ||
                b.Status == BookingStatus.InProgress);
            ordered = query.OrderBy(b => b.RequestedAt).ThenBy(b => b.Id);
        }
        else if (string.Equals(filter, "closed", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(b => b.Status == BookingStatus.Rejected || b.Status == BookingStatus.Cancelled);
            ordered = query.OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Id);
        }
        else
        {
            if (!Enum.TryParse<BookingStatus>(filter, true, out var parsed) || !Enum.IsDefined(parsed))
                throw AppException.Validation("status", "invalid");

            query = query.Where(b => b.Status == parsed);
            ordered = parsed switch
            {
                BookingStatus.Completed => query.OrderByDescending(b => b.CompletedAt).ThenBy(b => b.Id),
                BookingStatus.Rejected or BookingStatus.Cancelled =>
                    query.OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Id),
                _ => query.OrderBy(b => b.RequestedAt).ThenBy(b => b.Id)
            };
        }

        var total = await query.CountAsync(ct);

        var rows = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new
            {
                b.Id,
                b.Status,
                b.CategoryId,
                CategoryNameAr = b.Category.NameAr,
                CategoryNameEn = b.Category.NameEn,
                CategoryIcon = b.Category.IconName,
                b.Description,
                CustomerName = b.Customer.FullName,
                WorkerName = b.Worker.DisplayName,
                b.Worker.PriceFrom,
                b.AreaId,
                AreaNameAr = b.Area.NameAr,
                AreaNameEn = b.Area.NameEn,
                b.RequestedAt,
                b.CreatedAt,
                b.AcceptedAt,
                b.StartedAt,
                b.CompletedAt
            })
            .ToListAsync(ct);

        var items = rows
            .Select(r => new BookingListItemDto(
                r.Id,
                r.Status.ToString(),
                r.CategoryId,
                r.CategoryNameAr,
                r.CategoryNameEn,
                r.CategoryIcon,
                r.Description,
                role == CustomerRole ? r.WorkerName : r.CustomerName,
                r.PriceFrom,
                r.AreaId,
                r.AreaNameAr,
                r.AreaNameEn,
                r.RequestedAt,
                r.CreatedAt,
                r.AcceptedAt,
                r.StartedAt,
                r.CompletedAt,
                !IsContactVisible(r.Status)))
            .ToList();

        return new BookingPageDto(items, total);
    }

    public async Task<BookingDetailDto> GetAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await LoadAsync(bookingId, track: false, ct);
        return ToDetail(booking, RoleIn(booking, userId));
    }

    // ------------------------------------------------------------ transitions

    public async Task<BookingDetailDto> AcceptAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await LoadAsync(bookingId, track: true, ct);
        RequireWorker(booking, userId);
        RequireStatus(booking, BookingStatus.Pending);

        var now = _clock.UtcNow;
        booking.Status = BookingStatus.Accepted;
        booking.AcceptedAt = now;

        _db.BookingEvents.Add(NewEvent(booking.Id, BookingEventType.Accepted, userId, null, now));
        _db.Notifications.Add(BookingNotifications.Accepted(
            booking.CustomerId, booking.Id, booking.Worker.DisplayName, booking.Description, booking.RequestedAt, now));
        await SaveAsync(ct);

        return await GetAsync(userId, bookingId, ct);
    }

    public async Task<BookingDetailDto> RejectAsync(
        Guid userId, Guid bookingId, string? reason, CancellationToken ct)
    {
        var booking = await LoadAsync(bookingId, track: true, ct);
        RequireWorker(booking, userId);
        RequireStatus(booking, BookingStatus.Pending);

        var text = RequiredText(reason, "reason", MaxReason);

        var now = _clock.UtcNow;
        booking.Status = BookingStatus.Rejected;
        booking.RejectReason = text;

        _db.BookingEvents.Add(NewEvent(booking.Id, BookingEventType.Rejected, userId, text, now));
        _db.Notifications.Add(BookingNotifications.Rejected(
            booking.CustomerId, booking.Id, booking.Worker.DisplayName, booking.Description, text, now));
        await SaveAsync(ct);

        return await GetAsync(userId, bookingId, ct);
    }

    public async Task<BookingDetailDto> CancelAsync(
        Guid userId, Guid bookingId, string? reason, CancellationToken ct)
    {
        var booking = await LoadAsync(bookingId, track: true, ct);
        var role = RoleIn(booking, userId);

        string? text;
        switch (booking.Status)
        {
            // Before the worker answers only the customer can withdraw; the reason is optional.
            case BookingStatus.Pending when role == CustomerRole:
                text = OptionalText(reason, MaxReason);
                break;

            // After acceptance either side can cancel, and must say why.
            case BookingStatus.Accepted:
                text = RequiredText(reason, "reason", MaxReason);
                break;

            // InProgress and closed bookings cannot be cancelled (an InProgress one can be reported).
            default:
                throw AppException.Conflict(ErrorCodes.BookingInvalidTransition);
        }

        var now = _clock.UtcNow;
        booking.Status = BookingStatus.Cancelled;
        booking.CancelReason = text;
        booking.CancelledByUserId = userId;

        var recipientId = role == CustomerRole ? booking.WorkerId : booking.CustomerId;
        var actorName = role == CustomerRole ? booking.Customer.FullName : booking.Worker.DisplayName;

        _db.BookingEvents.Add(NewEvent(booking.Id, BookingEventType.Cancelled, userId, text, now));
        _db.Notifications.Add(BookingNotifications.Cancelled(
            recipientId, booking.Id, actorName, booking.Description, text, now));
        await SaveAsync(ct);

        return await GetAsync(userId, bookingId, ct);
    }

    public async Task<BookingDetailDto> StartAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await LoadAsync(bookingId, track: true, ct);
        RequireWorker(booking, userId);
        RequireStatus(booking, BookingStatus.Accepted);

        var now = _clock.UtcNow;
        booking.Status = BookingStatus.InProgress;
        booking.StartedAt = now;

        _db.BookingEvents.Add(NewEvent(booking.Id, BookingEventType.Started, userId, null, now));
        _db.Notifications.Add(BookingNotifications.Started(
            booking.CustomerId, booking.Id, booking.Worker.DisplayName, booking.Description, now));
        await SaveAsync(ct);

        return await GetAsync(userId, bookingId, ct);
    }

    public async Task<BookingDetailDto> CompleteAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await LoadAsync(bookingId, track: true, ct);
        RequireWorker(booking, userId);
        RequireStatus(booking, BookingStatus.InProgress);

        var now = _clock.UtcNow;
        booking.Status = BookingStatus.Completed;
        booking.CompletedAt = now;

        _db.BookingEvents.Add(NewEvent(booking.Id, BookingEventType.Completed, userId, null, now));
        _db.Notifications.Add(BookingNotifications.Completed(
            booking.CustomerId, booking.Id, booking.Worker.DisplayName, now));
        await SaveAsync(ct);

        return await GetAsync(userId, bookingId, ct);
    }

    public async Task ReportAsync(Guid userId, Guid bookingId, string? message, CancellationToken ct)
    {
        var booking = await LoadAsync(bookingId, track: true, ct);
        var role = RoleIn(booking, userId);
        RequireStatus(booking, BookingStatus.InProgress);

        var text = RequiredText(message, "message", MaxReport);
        var now = _clock.UtcNow;

        _db.BookingReports.Add(new BookingReport
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            ReporterUserId = userId,
            Message = text,
            CreatedAt = now
        });

        var reporter = role == CustomerRole ? booking.Customer.FullName : booking.Worker.DisplayName;
        var admins = await _db.Users
            .Where(u => u.Role == UserRole.Admin && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(ct);

        foreach (var adminId in admins)
            _db.Notifications.Add(BookingNotifications.ReportReceived(
                adminId, booking.Id, reporter, booking.Description, now));

        await SaveAsync(ct);
    }

    // ---------------------------------------------------------------- helpers

    private async Task<Booking> LoadAsync(Guid bookingId, bool track, CancellationToken ct)
    {
        IQueryable<Booking> query = _db.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Worker).ThenInclude(w => w.User)
            .Include(b => b.Category)
            .Include(b => b.Area)
            .Include(b => b.Events)
            .Include(b => b.Review);

        if (!track) query = query.AsNoTracking();

        var booking = await query.FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) throw new AppException(404, ErrorCodes.NotFound);

        // The review's author is always the booking's customer, so no second include is needed.
        return booking;
    }

    /// <summary>Customer or Worker. Anyone else gets 404, so the existence of a booking is never leaked.</summary>
    private static string RoleIn(Booking booking, Guid userId)
    {
        if (booking.CustomerId == userId) return CustomerRole;
        if (booking.WorkerId == userId) return WorkerRole;
        throw new AppException(404, ErrorCodes.NotFound);
    }

    private static void RequireWorker(Booking booking, Guid userId)
    {
        if (RoleIn(booking, userId) != WorkerRole) throw AppException.Forbidden();
    }

    private static void RequireStatus(Booking booking, BookingStatus expected)
    {
        if (booking.Status != expected)
            throw AppException.Conflict(ErrorCodes.BookingInvalidTransition);
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw AppException.Conflict(ErrorCodes.BookingInvalidTransition);
        }
    }

    private static BookingEvent NewEvent(
        Guid bookingId, BookingEventType type, Guid actorUserId, string? note, DateTime now) =>
        new()
        {
            Id = Guid.NewGuid(),
            BookingId = bookingId,
            Type = type,
            ActorUserId = actorUserId,
            Note = note,
            CreatedAt = now
        };

    private static string RequiredText(string? value, string field, int max)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0) throw AppException.Validation(field, "required");
        if (text.Length > max) throw AppException.Validation(field, "too_long");
        return text;
    }

    private static string? OptionalText(string? value, int max)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0) return null;
        if (text.Length > max) throw AppException.Validation("reason", "too_long");
        return text;
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    /// <summary>Phone and address are shared only while the work is on, or done. Never after a cancel or a reject.</summary>
    private static bool IsContactVisible(BookingStatus status) =>
        status == BookingStatus.Accepted ||
        status == BookingStatus.InProgress ||
        status == BookingStatus.Completed;

    private static BookingDetailDto ToDetail(Booking b, string role)
    {
        var isCustomer = role == CustomerRole;
        var visible = IsContactVisible(b.Status);

        var counterpart = isCustomer
            ? new BookingPartyDto(b.WorkerId, b.Worker.DisplayName, visible ? b.Worker.User.Phone : null)
            : new BookingPartyDto(b.CustomerId, b.Customer.FullName, visible ? b.Customer.Phone : null);

        // Customers always see their own address. Workers see it only after acceptance.
        var address = isCustomer || visible ? b.Address : null;

        string? cancelledByRole = null;
        string? cancelledByName = null;
        if (b.CancelledByUserId is Guid cancelledBy)
        {
            if (cancelledBy == b.CustomerId)
            {
                cancelledByRole = CustomerRole;
                cancelledByName = NameFormat.Short(b.Customer.FullName);
            }
            else
            {
                cancelledByRole = WorkerRole;
                cancelledByName = b.Worker.DisplayName;
            }
        }

        var events = b.Events
            .OrderBy(e => e.CreatedAt)
            .ThenBy(e => (int)e.Type)
            .Select(e => e.ActorUserId == b.CustomerId
                ? new BookingEventDto(
                    e.Type.ToString(), CustomerRole, NameFormat.Short(b.Customer.FullName), e.Note, e.CreatedAt)
                : new BookingEventDto(
                    e.Type.ToString(), WorkerRole, b.Worker.DisplayName, e.Note, e.CreatedAt))
            .ToList();

        BookingReviewDto? review = b.Review is null
            ? null
            : new BookingReviewDto(
                b.Review.Id,
                b.Review.Rating,
                b.Review.Comment,
                NameFormat.Short(b.Customer.FullName),
                b.Review.CreatedAt);

        return new BookingDetailDto(
            b.Id,
            b.Status.ToString(),
            role,
            b.CategoryId,
            b.Category.NameAr,
            b.Category.NameEn,
            b.Category.IconName,
            b.Description,
            b.AreaId,
            b.Area.NameAr,
            b.Area.NameEn,
            address,
            b.Worker.PriceFrom,
            b.RequestedAt,
            b.CreatedAt,
            b.AcceptedAt,
            b.StartedAt,
            b.CompletedAt,
            b.RejectReason,
            b.CancelReason,
            cancelledByRole,
            cancelledByName,
            !visible,
            counterpart,
            ActionsFor(b, role),
            events,
            review);
    }

    private static IReadOnlyList<string> ActionsFor(Booking b, string role)
    {
        var actions = new List<string>();

        if (role == CustomerRole)
        {
            switch (b.Status)
            {
                case BookingStatus.Pending:
                case BookingStatus.Accepted:
                    actions.Add("cancel");
                    break;
                case BookingStatus.InProgress:
                    actions.Add("report");
                    break;
                case BookingStatus.Completed:
                    if (b.Review is null) actions.Add("review");
                    break;
            }
        }
        else
        {
            switch (b.Status)
            {
                case BookingStatus.Pending:
                    actions.Add("accept");
                    actions.Add("reject");
                    break;
                case BookingStatus.Accepted:
                    actions.Add("start");
                    actions.Add("cancel");
                    break;
                case BookingStatus.InProgress:
                    actions.Add("complete");
                    actions.Add("report");
                    break;
            }
        }

        return actions;
    }
}
