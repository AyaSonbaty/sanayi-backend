using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;

namespace Sanayi.Infrastructure.Services;

/// <summary>Names as shown to the other side: "Ahmed Hassan" becomes "Ahmed H." (first name + initial).</summary>
internal static class NameFormat
{
    public static string Short(string? fullName)
    {
        // A deleted account keeps its label as is ("حساب محذوف"), not "حساب م.".
        if (fullName == AccountDeletionRules.DeletedName) return AccountDeletionRules.DeletedName;

        var parts = (fullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return string.Empty;
        if (parts.Length == 1) return parts[0];

        var last = parts[^1];
        return $"{parts[0]} {last[0]}.";
    }
}

/// <summary>
/// The Arabic text of every booking notification, in one place. The booking service and the demo-data
/// seeder both use it, so seeded notifications look exactly like real ones.
/// Titles are capped at 150 characters and bodies at 400 (the column sizes).
/// </summary>
internal static class BookingNotifications
{
    private const int MaxTitle = 150;
    private const int MaxBody = 400;
    private const int SnippetLength = 40;
    private const int ReasonLength = 120;

    public static Notification Created(
        Guid workerId, Guid bookingId, string customerName, string description, DateTime now) =>
        Build(workerId, NotificationType.BookingCreated, bookingId, now,
            "طلب جديد",
            $"طلب جديد من {customerName}: «{Snippet(description)}». الرد مطلوب لتأكيد الموعد.");

    public static Notification Accepted(
        Guid customerId, Guid bookingId, string workerName, string description, DateTime requestedAt, DateTime now) =>
        Build(customerId, NotificationType.BookingAccepted, bookingId, now,
            "تم قبول طلبك",
            $"قبل {workerName} طلب «{Snippet(description)}». الموعد: {CairoTime.Format(requestedAt)}.");

    public static Notification Rejected(
        Guid customerId, Guid bookingId, string workerName, string description, string? reason, DateTime now) =>
        Build(customerId, NotificationType.BookingRejected, bookingId, now,
            "تم رفض الطلب",
            $"رفض {workerName} طلب «{Snippet(description)}».{ReasonSentence(reason)}");

    public static Notification Cancelled(
        Guid recipientId, Guid bookingId, string actorName, string description, string? reason, DateTime now) =>
        Build(recipientId, NotificationType.BookingCancelled, bookingId, now,
            "تم إلغاء الحجز",
            $"ألغى {actorName} حجز «{Snippet(description)}».{ReasonSentence(reason)}");

    public static Notification Started(
        Guid customerId, Guid bookingId, string workerName, string description, DateTime now) =>
        Build(customerId, NotificationType.BookingStarted, bookingId, now,
            "بدأ التنفيذ",
            $"بدأ {workerName} تنفيذ طلب «{Snippet(description)}».");

    public static Notification Completed(
        Guid customerId, Guid bookingId, string workerName, DateTime now) =>
        Build(customerId, NotificationType.BookingCompleted, bookingId, now,
            "اكتمل الحجز",
            $"أتم {workerName} العمل. يمكنك إضافة تقييمك خلال 7 أيام.");

    public static Notification ReviewReceived(
        Guid workerId, Guid bookingId, string customerName, int rating, string description, DateTime now) =>
        Build(workerId, NotificationType.ReviewReceived, bookingId, now,
            "تقييم جديد",
            $"قيّم {customerName} خدمتك «{Snippet(description)}» بـ {rating} من 5.");

    public static Notification ReportReceived(
        Guid adminId, Guid bookingId, string reporterName, string description, DateTime now) =>
        Build(adminId, NotificationType.ReportReceived, bookingId, now,
            "بلاغ جديد",
            $"بلاغ من {reporterName} على الحجز «{Snippet(description)}».");

    // ---------------------------------------------------------------- helpers

    private static Notification Build(
        Guid userId, NotificationType type, Guid bookingId, DateTime now, string title, string body) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            Title = Cut(title, MaxTitle),
            Body = Cut(body, MaxBody),
            RefType = NotificationRefType.Booking,
            RefId = bookingId,
            IsRead = false,
            CreatedAt = now
        };

    private static string Snippet(string text) => Cut(OneLine(text), SnippetLength);

    private static string ReasonSentence(string? reason)
    {
        var clean = OneLine(reason ?? string.Empty).TrimEnd('.', ' ');
        return clean.Length == 0 ? string.Empty : $" السبب: {Cut(clean, ReasonLength)}.";
    }

    private static string OneLine(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Cut(string text, int max) =>
        text.Length <= max ? text : text[..(max - 1)] + "…";
}
