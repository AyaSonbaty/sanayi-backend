namespace Sanayi.Domain.Enums;

/// <summary>Booking lifecycle: Pending -> Accepted -> InProgress -> Completed, or Rejected / Cancelled.</summary>
public enum BookingStatus
{
    Pending = 1,
    Accepted = 2,
    InProgress = 3,
    Completed = 4,
    Rejected = 5,
    Cancelled = 6
}
