using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Admin;
using Sanayi.Application.Common;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed class AdminModerationService : IAdminModerationService
{
    private const int MaxPageSize = 50;

    private readonly SanayiDbContext _db;
    private readonly IClock _clock;

    public AdminModerationService(SanayiDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<AdminReportPage> GetReportsAsync(int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var total = await _db.BookingReports.CountAsync(ct);

        var rows = await _db.BookingReports
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                r.Id,
                r.BookingId,
                r.Message,
                r.CreatedAt,
                r.ReporterUserId,
                BookingStatus = r.Booking.Status,
                r.Booking.Description,
                CategoryNameAr = r.Booking.Category.NameAr,
                CategoryNameEn = r.Booking.Category.NameEn,
                CustomerId = r.Booking.CustomerId,
                CustomerName = r.Booking.Customer.FullName,
                CustomerEmail = r.Booking.Customer.Email,
                CustomerActive = r.Booking.Customer.IsActive,
                WorkerId = r.Booking.WorkerId,
                WorkerName = r.Booking.Worker.DisplayName,
                WorkerEmail = r.Booking.Worker.User.Email,
                WorkerActive = r.Booking.Worker.User.IsActive
            })
            .ToListAsync(ct);

        var items = rows
            .Select(r =>
            {
                var customer = new AdminReportPartyDto(
                    r.CustomerId,
                    r.CustomerName,
                    BookingRules.CustomerRole,
                    r.CustomerActive,
                    AdminModerationRules.IsDeletedAccount(r.CustomerEmail));

                var worker = new AdminReportPartyDto(
                    r.WorkerId,
                    r.WorkerName,
                    BookingRules.WorkerRole,
                    r.WorkerActive,
                    AdminModerationRules.IsDeletedAccount(r.WorkerEmail));

                // The report is about the other side of the booking.
                var reporterIsCustomer = r.ReporterUserId == r.CustomerId;

                return new AdminReportDto(
                    r.Id,
                    r.BookingId,
                    r.Message,
                    r.CreatedAt,
                    r.BookingStatus.ToString(),
                    r.Description,
                    r.CategoryNameAr,
                    r.CategoryNameEn,
                    reporterIsCustomer ? customer : worker,
                    reporterIsCustomer ? worker : customer);
            })
            .ToList();

        return new AdminReportPage(items, total);
    }

    public Task SuspendAsync(Guid userId, CancellationToken ct) => SetActiveAsync(userId, false, ct);

    public Task ReactivateAsync(Guid userId, CancellationToken ct) => SetActiveAsync(userId, true, ct);

    private async Task SetActiveAsync(Guid userId, bool active, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        var refusal = AdminModerationRules.RefusalFor(user.Role, user.Email);
        if (refusal == ErrorCodes.Forbidden) throw AppException.Forbidden();
        if (refusal is not null) throw AppException.Conflict(refusal);

        if (user.IsActive == active) return;
        user.IsActive = active;

        if (!active)
        {
            // Every device signs out. The current access token still works until it expires (15 minutes),
            // but it can never be renewed, and signing in again is refused (account_disabled).
            var now = _clock.UtcNow;
            var tokens = await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ToListAsync(ct);
            foreach (var token in tokens) token.RevokedAt = now;
        }

        await _db.SaveChangesAsync(ct);
    }
}
