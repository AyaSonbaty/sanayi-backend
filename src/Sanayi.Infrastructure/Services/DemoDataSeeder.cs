using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Sanayi.Application.Abstractions;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed record DemoSeedResult(
    int CustomersCreated,
    int WorkersCreated,
    int BookingsCreated,
    int ReviewsCreated,
    int NotificationsCreated,
    bool BookingsSkipped);

/// <summary>
/// Development only. Adds approved demo workers, a second demo customer, bookings in every status with
/// their timelines, reviews and notifications, so every Phase 3 screen has real data on the first run.
/// Safe to run again: accounts are found by email, and bookings are only added when the demo customers
/// have none (or after reset=true, which first removes the demo customers' bookings).
/// It reuses the demo accounts seeded in phase 0 (ahmed.hassan and mahmoud.elshimy) as they are.
/// </summary>
public sealed class DemoDataSeeder
{
    private const string AhmedEmail = "ahmed.hassan@sanayi.test";
    private const string MahmoudEmail = "mahmoud.elshimy@sanayi.test";
    private const string MonaEmail = "mona.adel@sanayi.test";

    private readonly SanayiDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IConfiguration _config;
    private readonly IClock _clock;

    private string _password = string.Empty;
    private DateTime _now;
    private int _customersCreated;
    private int _workersCreated;

    public DemoDataSeeder(
        SanayiDbContext db, IPasswordHasher<User> hasher, IConfiguration config, IClock clock)
    {
        _db = db;
        _hasher = hasher;
        _config = config;
        _clock = clock;
    }

    public async Task<DemoSeedResult> SeedAsync(bool reset, CancellationToken ct)
    {
        _password = _config["Seed:DemoPassword"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_password))
            throw new InvalidOperationException(
                "Seed:DemoPassword is missing. Set it with: dotnet user-secrets set \"Seed:DemoPassword\" \"...\"");

        _now = _clock.UtcNow;
        _customersCreated = 0;
        _workersCreated = 0;

        var categories = await _db.Categories.ToListAsync(ct);
        var areas = await _db.Areas.OrderBy(a => a.SortOrder).ToListAsync(ct);
        if (categories.Count == 0 || areas.Count == 0)
            throw new InvalidOperationException("Categories and areas are not seeded yet. Run the API once first.");

        Category Cat(string icon) => categories.FirstOrDefault(c => c.IconName == icon) ?? categories[0];
        Area At(int index) => areas[Math.Min(index, areas.Count - 1)];

        // ------------------------------------------------------------ accounts

        var ahmed = await EnsureCustomerAsync(AhmedEmail, "أحمد حسن", "+201112345678", ct);
        var mona = await EnsureCustomerAsync(MonaEmail, "منى عادل", "+201212345678", ct);

        var mahmoud = await EnsureExistingWorkerAsync(MahmoudEmail, Cat("plumbing"), Cat("home_repair_service"), At(0), At(1), At(2), ct);

        var ibrahim = await EnsureWorkerAsync(
            "ibrahim.elgamal@sanayi.test", "إبراهيم الجمال", "+201012345601", 120, 6,
            "كهربائي منازل بخبرة 6 سنوات في تأسيس وصيانة الدوائر وتركيب لوحات التوزيع والإضاءة.",
            new[] { Cat("bolt") }, new[] { At(1), At(0) }, ct);

        var tarek = await EnsureWorkerAsync(
            "tarek.abdelrahman@sanayi.test", "طارق عبد الرحمن", "+201012345602", 200, 10,
            "نجار أبواب ومطابخ وغرف نوم، أصنع وأصلح بدقة وأسلّم في الموعد المتفق عليه.",
            new[] { Cat("carpenter") }, new[] { At(6), At(0), At(2) }, ct);

        var hani = await EnsureWorkerAsync(
            "hani.elshazly@sanayi.test", "هاني الشاذلي", "+201012345603", 200, 7,
            "فني تكييف: تركيب وصيانة وشحن غاز وتنظيف الوحدات الداخلية والخارجية.",
            new[] { Cat("ac_unit") }, new[] { At(2), At(0) }, ct);

        var adel = await EnsureWorkerAsync(
            "adel.elbuhairi@sanayi.test", "عادل البحيري", "+201012345604", 180, 9,
            "نقاش شقق وفيلات، دهانات داخلية وخارجية وأعمال الجبس والمعجون.",
            new[] { Cat("format_paint") }, new[] { At(8), At(3) }, ct);

        var yasser = await EnsureWorkerAsync(
            "yasser.eldumyati@sanayi.test", "ياسر الدمياطي", "+201012345605", 250, 5,
            "تنظيف شقق بعد التشطيب وتنظيف عميق للمنازل بمعدات احترافية.",
            new[] { Cat("cleaning_services") }, new[] { At(3), At(0) }, ct);

        await _db.SaveChangesAsync(ct);

        // ------------------------------------------------------------ bookings

        var demoCustomerIds = new[] { ahmed.Id, mona.Id };
        var hasBookings = await _db.Bookings.AnyAsync(b => demoCustomerIds.Contains(b.CustomerId), ct);

        if (hasBookings && !reset)
            return new DemoSeedResult(_customersCreated, _workersCreated, 0, 0, 0, true);

        if (hasBookings) await RemoveDemoBookingsAsync(demoCustomerIds, ct);

        var bookings = new List<Booking>();
        var reviews = new List<Review>();
        var notifications = new List<Notification>();

        // Mahmoud: one waiting request from each customer, one accepted, and two finished jobs with reviews.
        AddBooking(ahmed, mahmoud, Cat("plumbing"), At(0),
            "تسريب مياه أسفل حوض المطبخ", "شارع الجمهورية، عمارة 12، الدور الثالث",
            Local(2, 10), BookingStatus.Pending, _now.AddHours(-2), null, null, null,
            bookings, reviews, notifications);

        AddBooking(mona, mahmoud, Cat("plumbing"), At(0),
            "تركيب سخان مياه جديد في الحمام", "شارع بورسعيد، عمارة 4، الدور الثاني",
            Local(3, 16), BookingStatus.Pending, _now.AddHours(-3), null, null, null,
            bookings, reviews, notifications);

        AddBooking(mona, mahmoud, Cat("plumbing"), At(0),
            "تغيير خلاط المطبخ وإصلاح الوصلات", "شارع بورسعيد، عمارة 4، الدور الثاني",
            Local(1, 13), BookingStatus.Accepted, _now.AddDays(-1), null, null, null,
            bookings, reviews, notifications);

        AddBooking(ahmed, mahmoud, Cat("plumbing"), At(0),
            "إصلاح خلاط الحمام وتغيير الوصلات", "شارع الجمهورية، عمارة 12، الدور الثالث",
            Local(-19, 13), BookingStatus.Completed, _now.AddDays(-20), null, 5,
            "وصل في الميعاد وحل مشكلة التسريب بسرعة، والتعامل كان محترمًا.",
            bookings, reviews, notifications);

        AddBooking(ahmed, mahmoud, Cat("plumbing"), At(0),
            "تغيير سخان كهربائي", "شارع الجمهورية، عمارة 12، الدور الثالث",
            Local(-29, 17), BookingStatus.Completed, _now.AddDays(-30), null, 4,
            "شغل نظيف وسعر مناسب، وتأخر قليلًا عن الموعد.",
            bookings, reviews, notifications);

        // Ahmed with the other workers: one booking in each of the remaining statuses.
        AddBooking(ahmed, ibrahim, Cat("bolt"), At(1),
            "تغيير مفاتيح الإنارة في غرفتين", "شارع الجمهورية، عمارة 12، الدور الثالث",
            Local(1, 16), BookingStatus.Accepted, _now.AddDays(-1), null, null, null,
            bookings, reviews, notifications);

        AddBooking(ahmed, hani, Cat("ac_unit"), At(2),
            "تنظيف وفحص وحدة تكييف", "شارع الجمهورية، عمارة 12، الدور الثالث",
            _now.AddHours(-1), BookingStatus.InProgress, _now.AddDays(-2), null, null, null,
            bookings, reviews, notifications);

        AddBooking(ahmed, tarek, Cat("carpenter"), At(6),
            "إصلاح باب غرفة النوم", "شارع الجمهورية، عمارة 12، الدور الثالث",
            Local(-8, 12), BookingStatus.Completed, _now.AddDays(-9), null, 5,
            "عمل ممتاز في تعديل الباب، والتعامل محترم والموعد ملتزم به.",
            bookings, reviews, notifications);

        AddBooking(ahmed, adel, Cat("format_paint"), At(8),
            "دهان غرفة المعيشة", "شارع الجمهورية، عمارة 12، الدور الثالث",
            Local(-4, 9), BookingStatus.Rejected, _now.AddDays(-5), "الصنايعي غير متاح في هذا اليوم", null, null,
            bookings, reviews, notifications);

        AddBooking(ahmed, yasser, Cat("cleaning_services"), At(3),
            "تنظيف شقة بعد التشطيب", "شارع الجمهورية، عمارة 12، الدور الثالث",
            Local(-5, 18), BookingStatus.Cancelled, _now.AddDays(-6), "تغيّر الموعد المناسب", null, null,
            bookings, reviews, notifications);

        _db.Bookings.AddRange(bookings);
        _db.Reviews.AddRange(reviews);
        _db.Notifications.AddRange(notifications);
        await _db.SaveChangesAsync(ct);

        // The review rows are in, so the worker rating is recalculated from them (the real rule).
        foreach (var workerId in reviews.Select(r => r.WorkerId).Distinct())
        {
            var ratings = await _db.Reviews.Where(r => r.WorkerId == workerId).Select(r => r.Rating).ToListAsync(ct);
            var profile = await _db.WorkerProfiles.FirstAsync(p => p.UserId == workerId, ct);
            profile.RatingCount = ratings.Count;
            profile.RatingAvg = ratings.Count == 0 ? 0 : Math.Round((decimal)ratings.Average(), 2);
        }

        await _db.SaveChangesAsync(ct);

        return new DemoSeedResult(
            _customersCreated, _workersCreated, bookings.Count, reviews.Count, notifications.Count, false);
    }

    // ---------------------------------------------------------------- accounts

    private async Task<User> EnsureCustomerAsync(string email, string fullName, string phone, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is not null)
        {
            if (string.IsNullOrWhiteSpace(user.Phone)) user.Phone = phone;
            return user;
        }

        user = NewUser(email, fullName, phone, UserRole.Customer);
        _db.Users.Add(user);
        _customersCreated++;
        return user;
    }

    /// <summary>The phase 0 demo worker. Only fills in what is missing (categories, areas, phone).</summary>
    private async Task<User> EnsureExistingWorkerAsync(
        string email, Category first, Category second, Area a1, Area a2, Area a3, CancellationToken ct)
    {
        var user = await _db.Users
            .Include(u => u.WorkerProfile!).ThenInclude(p => p.Categories)
            .Include(u => u.WorkerProfile!).ThenInclude(p => p.Areas)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || user.WorkerProfile is null)
            throw new InvalidOperationException(
                $"The demo worker {email} was not found. Run the API once so the phase 0 seed creates it.");

        if (string.IsNullOrWhiteSpace(user.Phone)) user.Phone = "+201012345600";

        var profile = user.WorkerProfile;
        if (profile.Categories.Count == 0)
        {
            _db.WorkerCategories.Add(new WorkerCategory { WorkerId = user.Id, CategoryId = first.Id });
            _db.WorkerCategories.Add(new WorkerCategory { WorkerId = user.Id, CategoryId = second.Id });
        }

        if (profile.Areas.Count == 0)
        {
            foreach (var area in new[] { a1, a2, a3 })
                _db.WorkerAreas.Add(new WorkerArea { WorkerId = user.Id, AreaId = area.Id });
        }

        return user;
    }

    private async Task<User> EnsureWorkerAsync(
        string email, string fullName, string phone, int priceFrom, int years, string bio,
        Category[] categories, Area[] areas, CancellationToken ct)
    {
        var existing = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (existing is not null) return existing;

        var user = NewUser(email, fullName, phone, UserRole.Worker);
        _db.Users.Add(user);

        _db.WorkerProfiles.Add(new WorkerProfile
        {
            UserId = user.Id,
            DisplayName = fullName,
            Bio = bio,
            YearsExperience = years,
            PriceFrom = priceFrom,
            VerificationStatus = VerificationStatus.Approved,
            SubmittedAt = _now.AddDays(-40),
            ReviewedAt = _now.AddDays(-38),
            RatingAvg = 0,
            RatingCount = 0
        });

        foreach (var category in categories)
            _db.WorkerCategories.Add(new WorkerCategory { WorkerId = user.Id, CategoryId = category.Id });

        foreach (var area in areas.DistinctBy(a => a.Id))
            _db.WorkerAreas.Add(new WorkerArea { WorkerId = user.Id, AreaId = area.Id });

        _workersCreated++;
        return user;
    }

    private User NewUser(string email, string fullName, string phone, UserRole role)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            Phone = phone,
            Role = role,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = _now.AddDays(-45)
        };
        user.PasswordHash = _hasher.HashPassword(user, _password);
        return user;
    }

    // ---------------------------------------------------------------- bookings

    /// <summary>Today (Cairo) plus a number of days, at an hour of the day, as a UTC instant.</summary>
    private DateTime Local(int days, int hour) =>
        CairoTime.FromLocal(CairoTime.ToLocal(_now).Date.AddDays(days).AddHours(hour));

    private async Task RemoveDemoBookingsAsync(Guid[] customerIds, CancellationToken ct)
    {
        var bookingIds = await _db.Bookings
            .Where(b => customerIds.Contains(b.CustomerId))
            .Select(b => b.Id)
            .ToListAsync(ct);

        _db.Notifications.RemoveRange(
            await _db.Notifications.Where(n => n.RefId != null && bookingIds.Contains(n.RefId.Value)).ToListAsync(ct));
        _db.Reviews.RemoveRange(await _db.Reviews.Where(r => bookingIds.Contains(r.BookingId)).ToListAsync(ct));
        await _db.SaveChangesAsync(ct);

        // Events and reports are removed together with their booking (cascade).
        _db.Bookings.RemoveRange(await _db.Bookings.Where(b => bookingIds.Contains(b.Id)).ToListAsync(ct));
        await _db.SaveChangesAsync(ct);

        // Rating numbers of the workers whose reviews just went away.
        foreach (var profile in await _db.WorkerProfiles.Where(p => p.RatingCount > 0).ToListAsync(ct))
        {
            var ratings = await _db.Reviews.Where(r => r.WorkerId == profile.UserId).Select(r => r.Rating).ToListAsync(ct);
            profile.RatingCount = ratings.Count;
            profile.RatingAvg = ratings.Count == 0 ? 0 : Math.Round((decimal)ratings.Average(), 2);
        }

        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Builds one booking with the same timeline and notifications the real service would have produced.
    /// <paramref name="requestedAt"/> is also the start time of an in-progress job.
    /// </summary>
    private void AddBooking(
        User customer, User worker, Category category, Area area,
        string description, string address, DateTime requestedAt,
        BookingStatus status, DateTime createdAt, string? reason, int? rating, string? comment,
        List<Booking> bookings, List<Review> reviews, List<Notification> notifications)
    {
        var workerName = WorkerName(worker);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            WorkerId = worker.Id,
            CategoryId = category.Id,
            AreaId = area.Id,
            Address = address,
            Description = description,
            RequestedAt = requestedAt,
            Status = status,
            CreatedAt = createdAt
        };

        var events = new List<BookingEvent> { NewEvent(booking, BookingEventType.Created, customer.Id, null, createdAt) };
        var created = BookingNotifications.Created(worker.Id, booking.Id, customer.FullName, description, createdAt);
        var inbox = new List<Notification> { created };

        var acceptedAt = createdAt.AddMinutes(40);
        var startedAt = requestedAt;
        var completedAt = requestedAt.AddHours(2);

        if (status is BookingStatus.Accepted or BookingStatus.InProgress or BookingStatus.Completed)
        {
            booking.AcceptedAt = acceptedAt;
            events.Add(NewEvent(booking, BookingEventType.Accepted, worker.Id, null, acceptedAt));
            inbox.Add(BookingNotifications.Accepted(customer.Id, booking.Id, workerName, description, requestedAt, acceptedAt));
        }

        if (status is BookingStatus.InProgress or BookingStatus.Completed)
        {
            booking.StartedAt = startedAt;
            events.Add(NewEvent(booking, BookingEventType.Started, worker.Id, null, startedAt));
            inbox.Add(BookingNotifications.Started(customer.Id, booking.Id, workerName, description, startedAt));
        }

        if (status == BookingStatus.Completed)
        {
            booking.CompletedAt = completedAt;
            events.Add(NewEvent(booking, BookingEventType.Completed, worker.Id, null, completedAt));
            inbox.Add(BookingNotifications.Completed(customer.Id, booking.Id, workerName, completedAt));

            if (rating is int stars)
            {
                reviews.Add(new Review
                {
                    Id = Guid.NewGuid(),
                    BookingId = booking.Id,
                    CustomerId = customer.Id,
                    WorkerId = worker.Id,
                    Rating = stars,
                    Comment = comment,
                    CreatedAt = completedAt.AddHours(3)
                });
            }
        }

        if (status == BookingStatus.Rejected)
        {
            var rejectedAt = createdAt.AddHours(1);
            booking.RejectReason = reason;
            events.Add(NewEvent(booking, BookingEventType.Rejected, worker.Id, reason, rejectedAt));
            inbox.Add(BookingNotifications.Rejected(customer.Id, booking.Id, workerName, description, reason, rejectedAt));
        }

        if (status == BookingStatus.Cancelled)
        {
            var cancelledAt = createdAt.AddHours(2);
            booking.CancelReason = reason;
            booking.CancelledByUserId = customer.Id;
            events.Add(NewEvent(booking, BookingEventType.Cancelled, customer.Id, reason, cancelledAt));
            inbox.Add(BookingNotifications.Cancelled(worker.Id, booking.Id, customer.FullName, description, reason, cancelledAt));
        }

        // Older notifications are already read; the latest ones stay unread so the badge has a number.
        foreach (var notification in inbox)
            notification.IsRead = notification.CreatedAt < _now.AddDays(-1);

        bookings.Add(booking);
        _db.BookingEvents.AddRange(events);
        notifications.AddRange(inbox);
    }

    private static BookingEvent NewEvent(
        Booking booking, BookingEventType type, Guid actorUserId, string? note, DateTime at) =>
        new()
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            Type = type,
            ActorUserId = actorUserId,
            Note = note,
            CreatedAt = at
        };

    /// <summary>The name customers see: the worker profile's display name (or the account name).</summary>
    private string WorkerName(User worker)
    {
        var profile = _db.WorkerProfiles.Local.FirstOrDefault(p => p.UserId == worker.Id);
        return profile?.DisplayName ?? worker.WorkerProfile?.DisplayName ?? worker.FullName;
    }
}
