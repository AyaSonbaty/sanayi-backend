using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Bookings;
using Sanayi.Application.Common;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// Reading and clearing the signed-in user's notifications. Rows are written by the services that
/// cause them (bookings, verification), in the same transaction as the event itself.
/// </summary>
public sealed class NotificationService : INotificationService
{
    private const int MaxPageSize = 50;

    private readonly SanayiDbContext _db;

    public NotificationService(SanayiDbContext db) => _db = db;

    public async Task<NotificationPageDto> ListAsync(Guid userId, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId);

        var total = await query.CountAsync(ct);
        var unread = await query.CountAsync(n => !n.IsRead, ct);

        var rows = await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenBy(n => n.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = rows
            .Select(n => new NotificationDto(
                n.Id,
                n.Type.ToString(),
                n.Title,
                n.Body,
                n.RefType?.ToString(),
                n.RefId,
                n.IsRead,
                n.CreatedAt))
            .ToList();

        return new NotificationPageDto(items, total, unread);
    }

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct) =>
        _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);

    public async Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, ct);

        if (notification is null) throw new AppException(404, ErrorCodes.NotFound);

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task MarkAllReadAsync(Guid userId, CancellationToken ct)
    {
        var unread = await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(ct);

        if (unread.Count == 0) return;

        foreach (var notification in unread) notification.IsRead = true;
        await _db.SaveChangesAsync(ct);
    }
}
