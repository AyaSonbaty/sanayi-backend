namespace Sanayi.Domain.Enums;

/// <summary>One entry per step of the booking timeline shown in the app.</summary>
public enum BookingEventType
{
    Created = 1,
    Accepted = 2,
    Rejected = 3,
    Cancelled = 4,
    Started = 5,
    Completed = 6
}
