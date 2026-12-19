namespace Sanayi.Application.Account;

/// <summary>The password is asked again so nobody can delete an account from an unlocked phone by accident.</summary>
public sealed record DeleteAccountRequest(string? Password);

public interface IAccountDeletionService
{
    /// <summary>
    /// Deletes the signed-in account (customers and workers; the admin gets 403).
    /// Field error: <c>password: required | incorrect</c>.
    /// Conflict: <c>409 account_has_active_bookings</c> while a booking is Pending, Accepted or In progress.
    /// The account is anonymised, not removed, so the other side keeps its booking history:
    /// name, email, phone, area, worker photo and documents are wiped, every session is closed,
    /// and the email becomes free for a new registration.
    /// </summary>
    Task DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken ct);
}
