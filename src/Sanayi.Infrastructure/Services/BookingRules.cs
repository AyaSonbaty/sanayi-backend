using Sanayi.Domain.Enums;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// The booking rule table, free of the database so it can be tested on its own:
/// who may do what in which status, and when phone and address are shared.
/// <see cref="BookingService"/> sends exactly this list to the app as <c>actions</c>.
/// </summary>
public static class BookingRules
{
    public const string CustomerRole = "Customer";
    public const string WorkerRole = "Worker";

    public const string Accept = "accept";
    public const string Reject = "reject";
    public const string Cancel = "cancel";
    public const string Start = "start";
    public const string Complete = "complete";
    public const string Report = "report";
    public const string Review = "review";
    public const string EditReview = "editReview";

    /// <summary>Phone and address are shared only while the work is on, or done. Never after a cancel or a reject.</summary>
    public static bool IsContactVisible(BookingStatus status) =>
        status == BookingStatus.Accepted ||
        status == BookingStatus.InProgress ||
        status == BookingStatus.Completed;

    /// <param name="role"><see cref="CustomerRole"/> or <see cref="WorkerRole"/>.</param>
    /// <param name="hasReview">The booking already has a review.</param>
    /// <param name="reviewEditable">The review exists and is still inside its 7-day edit window.</param>
    public static IReadOnlyList<string> ActionsFor(
        BookingStatus status, string role, bool hasReview, bool reviewEditable)
    {
        var actions = new List<string>();

        if (role == CustomerRole)
        {
            switch (status)
            {
                case BookingStatus.Pending:
                case BookingStatus.Accepted:
                    actions.Add(Cancel);
                    break;
                case BookingStatus.InProgress:
                    actions.Add(Report);
                    break;
                case BookingStatus.Completed:
                    if (!hasReview) actions.Add(Review);
                    else if (reviewEditable) actions.Add(EditReview);
                    break;
            }
        }
        else if (role == WorkerRole)
        {
            switch (status)
            {
                case BookingStatus.Pending:
                    actions.Add(Accept);
                    actions.Add(Reject);
                    break;
                case BookingStatus.Accepted:
                    actions.Add(Start);
                    actions.Add(Cancel);
                    break;
                case BookingStatus.InProgress:
                    actions.Add(Complete);
                    actions.Add(Report);
                    break;
            }
        }

        return actions;
    }
}
