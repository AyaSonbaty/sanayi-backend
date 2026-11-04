using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Common;
using Sanayi.Application.Workers;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>Small helpers shared by the worker, verification and admin services.</summary>
internal static class WorkerAccess
{
    /// <summary>The signed-in worker's account, or 403 if the account is gone, disabled or not a worker.</summary>
    public static async Task<User> LoadWorkerUserAsync(SanayiDbContext db, Guid userId, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || !user.IsActive || user.Role != UserRole.Worker)
            throw AppException.Forbidden();
        return user;
    }

    public static WorkerDocumentDto ToDto(WorkerDocument d) =>
        new(d.Id, d.Type.ToString(), d.OriginalName, d.ContentType,
            d.SizeBytes, d.Status.ToString(), d.Note, d.UploadedAt);

    /// <summary>Builds a verification notification. The caller adds it to the context.</summary>
    public static Notification NewNotification(
        Guid userId, NotificationType type, string title, string body, Guid workerId, DateTime now) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            RefType = NotificationRefType.Verification,
            RefId = workerId,
            IsRead = false,
            CreatedAt = now
        };

    public static string CamelCase(string value) =>
        value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value[1..];
}
