using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Services;
using Xunit;

namespace Sanayi.Tests;

public class NotificationTextTests
{
    private static readonly DateTime Now = new(2026, 11, 7, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Worker = Guid.NewGuid();
    private static readonly Guid Customer = Guid.NewGuid();
    private static readonly Guid Booking = Guid.NewGuid();

    [Theory]
    [InlineData("Ahmed Hassan", "Ahmed H.")]
    [InlineData("أحمد حسن", "أحمد ح.")]
    [InlineData("  Mahmoud   El   Shimy ", "Mahmoud S.")]
    [InlineData("Mahmoud", "Mahmoud")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Names_shown_to_the_other_side_are_first_name_and_initial(string? fullName, string expected)
    {
        Assert.Equal(expected, NameFormat.Short(fullName));
    }

    [Fact]
    public void A_review_notification_goes_to_the_worker_and_points_to_the_booking()
    {
        var notification = BookingNotifications.ReviewReceived(Worker, Booking, "Ahmed H.", 4, "إصلاح تسريب", Now);

        Assert.Equal(Worker, notification.UserId);
        Assert.Equal(NotificationType.ReviewReceived, notification.Type);
        Assert.Equal(NotificationRefType.Booking, notification.RefType);
        Assert.Equal(Booking, notification.RefId);
        Assert.False(notification.IsRead);
        Assert.Equal("تقييم جديد", notification.Title);
        Assert.Contains("4 من 5", notification.Body);
        Assert.Contains("إصلاح تسريب", notification.Body);
    }

    [Fact]
    public void Texts_never_exceed_the_column_sizes_even_for_huge_input()
    {
        var huge = new string('س', 1000);
        var longName = new string('ب', 300);

        var notifications = new[]
        {
            BookingNotifications.Created(Worker, Booking, longName, huge, Now),
            BookingNotifications.Accepted(Customer, Booking, longName, huge, Now, Now),
            BookingNotifications.Rejected(Customer, Booking, longName, huge, huge, Now),
            BookingNotifications.Cancelled(Customer, Booking, longName, huge, huge, Now),
            BookingNotifications.Started(Customer, Booking, longName, huge, Now),
            BookingNotifications.Completed(Customer, Booking, longName, Now),
            BookingNotifications.ReviewReceived(Worker, Booking, longName, 5, huge, Now),
            BookingNotifications.ReportReceived(Customer, Booking, longName, huge, Now),
        };

        Assert.All(notifications, n =>
        {
            Assert.InRange(n.Title.Length, 1, 150);
            Assert.InRange(n.Body.Length, 1, 400);
        });
    }

    [Fact]
    public void The_booking_description_is_cut_to_one_short_line()
    {
        var description = "تسريب\nفي   المطبخ " + new string('ا', 200);

        var notification = BookingNotifications.Created(Worker, Booking, "Ahmed H.", description, Now);

        Assert.DoesNotContain('\n', notification.Body);
        Assert.DoesNotContain("  ", notification.Body);
        Assert.Contains("…", notification.Body);
    }

    [Fact]
    public void A_cancel_reason_is_added_as_a_sentence_only_when_there_is_one()
    {
        var withReason = BookingNotifications.Cancelled(Customer, Booking, "Ahmed H.", "تسريب", "ظرف طارئ.", Now);
        var withoutReason = BookingNotifications.Cancelled(Customer, Booking, "Ahmed H.", "تسريب", null, Now);

        Assert.EndsWith("السبب: ظرف طارئ.", withReason.Body);
        Assert.DoesNotContain("السبب", withoutReason.Body);
    }
}
