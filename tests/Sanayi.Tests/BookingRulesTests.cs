using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Services;
using Xunit;

namespace Sanayi.Tests;

/// <summary>
/// The booking rule table of the spec (section 3): who may do what in which status, and when phone and
/// address are shared. The booking service sends exactly this list to the app as <c>actions</c>,
/// so testing it tests what every button in the app is built from.
/// </summary>
public class BookingRulesTests
{
    public static TheoryData<BookingStatus, string[]> CustomerActions => new()
    {
        { BookingStatus.Pending, new[] { "cancel" } },
        { BookingStatus.Accepted, new[] { "cancel" } },
        { BookingStatus.InProgress, new[] { "report" } },
        { BookingStatus.Completed, new[] { "review" } },
        { BookingStatus.Rejected, Array.Empty<string>() },
        { BookingStatus.Cancelled, Array.Empty<string>() },
    };

    public static TheoryData<BookingStatus, string[]> WorkerActions => new()
    {
        { BookingStatus.Pending, new[] { "accept", "reject" } },
        { BookingStatus.Accepted, new[] { "start", "cancel" } },
        { BookingStatus.InProgress, new[] { "complete", "report" } },
        { BookingStatus.Completed, Array.Empty<string>() },
        { BookingStatus.Rejected, Array.Empty<string>() },
        { BookingStatus.Cancelled, Array.Empty<string>() },
    };

    [Theory]
    [MemberData(nameof(CustomerActions))]
    public void Customer_actions_follow_the_rule_table(BookingStatus status, string[] expected)
    {
        var actual = BookingRules.ActionsFor(status, BookingRules.CustomerRole, hasReview: false, reviewEditable: false);

        Assert.Equal(expected.OrderBy(x => x), actual.OrderBy(x => x));
    }

    [Theory]
    [MemberData(nameof(WorkerActions))]
    public void Worker_actions_follow_the_rule_table(BookingStatus status, string[] expected)
    {
        var actual = BookingRules.ActionsFor(status, BookingRules.WorkerRole, hasReview: false, reviewEditable: false);

        Assert.Equal(expected.OrderBy(x => x), actual.OrderBy(x => x));
    }

    [Theory]
    [InlineData(BookingRules.CustomerRole)]
    [InlineData(BookingRules.WorkerRole)]
    public void Nobody_can_cancel_a_booking_that_is_in_progress(string role)
    {
        // InProgress -> Cancelled: nobody (409). Either side may send a report instead.
        var actions = BookingRules.ActionsFor(BookingStatus.InProgress, role, hasReview: false, reviewEditable: false);

        Assert.DoesNotContain(BookingRules.Cancel, actions);
        Assert.Contains(BookingRules.Report, actions);
    }

    [Fact]
    public void Only_the_customer_of_a_completed_booking_can_review()
    {
        var customer = BookingRules.ActionsFor(BookingStatus.Completed, BookingRules.CustomerRole, false, false);
        var worker = BookingRules.ActionsFor(BookingStatus.Completed, BookingRules.WorkerRole, false, false);

        Assert.Contains(BookingRules.Review, customer);
        Assert.Empty(worker);

        foreach (var status in Enum.GetValues<BookingStatus>().Where(s => s != BookingStatus.Completed))
        {
            var actions = BookingRules.ActionsFor(status, BookingRules.CustomerRole, false, false);
            Assert.DoesNotContain(BookingRules.Review, actions);
        }
    }

    [Fact]
    public void A_review_can_be_sent_once_and_edited_only_inside_its_window()
    {
        // Not reviewed yet: "review". Reviewed and still editable: "editReview". Reviewed and expired: nothing.
        Assert.Equal(
            new[] { BookingRules.Review },
            BookingRules.ActionsFor(BookingStatus.Completed, BookingRules.CustomerRole, hasReview: false, reviewEditable: false));

        Assert.Equal(
            new[] { BookingRules.EditReview },
            BookingRules.ActionsFor(BookingStatus.Completed, BookingRules.CustomerRole, hasReview: true, reviewEditable: true));

        Assert.Empty(
            BookingRules.ActionsFor(BookingStatus.Completed, BookingRules.CustomerRole, hasReview: true, reviewEditable: false));
    }

    [Fact]
    public void Unknown_roles_get_no_actions()
    {
        foreach (var status in Enum.GetValues<BookingStatus>())
        {
            Assert.Empty(BookingRules.ActionsFor(status, "Admin", false, false));
            Assert.Empty(BookingRules.ActionsFor(status, string.Empty, false, false));
        }
    }

    [Theory]
    [InlineData(BookingStatus.Pending, false)]
    [InlineData(BookingStatus.Accepted, true)]
    [InlineData(BookingStatus.InProgress, true)]
    [InlineData(BookingStatus.Completed, true)]
    [InlineData(BookingStatus.Rejected, false)]
    [InlineData(BookingStatus.Cancelled, false)]
    public void Phone_and_address_are_shared_only_while_the_work_is_on_or_done(BookingStatus status, bool visible)
    {
        // Masking: also hidden again after Accepted -> Cancelled, and never shown after a reject.
        Assert.Equal(visible, BookingRules.IsContactVisible(status));
    }
}
