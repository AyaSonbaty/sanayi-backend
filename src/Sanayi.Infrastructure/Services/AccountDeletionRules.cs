using Sanayi.Domain.Enums;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// The fixed values and the one rule of account deletion, free of the database so they can be tested alone.
/// </summary>
public static class AccountDeletionRules
{
    /// <summary>What other people see in place of the real name (booking history, old reviews).</summary>
    public const string DeletedName = "حساب محذوف";

    /// <summary>Replaces the address of a deleted customer's old bookings.</summary>
    public const string RemovedAddress = "-";

    /// <summary>
    /// A unique placeholder for the freed email column. It is not a real mailbox (".invalid" is reserved),
    /// and the old email address becomes available for a new registration.
    /// </summary>
    public static string DeletedEmail(Guid userId) => $"deleted-{userId:N}@deleted.invalid";

    /// <summary>A booking that is still going: it blocks deletion until it is finished or cancelled.</summary>
    public static bool IsOpen(BookingStatus status) =>
        status == BookingStatus.Pending ||
        status == BookingStatus.Accepted ||
        status == BookingStatus.InProgress;
}
