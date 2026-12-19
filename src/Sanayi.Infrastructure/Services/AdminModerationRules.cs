using Sanayi.Application.Common;
using Sanayi.Domain.Enums;

namespace Sanayi.Infrastructure.Services;

/// <summary>Who can be suspended or restored, free of the database so it can be tested alone.</summary>
public static class AdminModerationRules
{
    /// <summary>The reserved domain of the placeholder email a deleted account gets (see AccountDeletionRules).</summary>
    public const string DeletedEmailSuffix = "@deleted.invalid";

    public static bool IsDeletedAccount(string? email) =>
        !string.IsNullOrEmpty(email) &&
        email.EndsWith(DeletedEmailSuffix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The error code that refuses the change, or null when the account may be suspended or restored.
    /// Admin accounts are never touched here, and a deleted account has nothing left to bring back.
    /// </summary>
    public static string? RefusalFor(UserRole role, string? email)
    {
        if (role == UserRole.Admin) return ErrorCodes.Forbidden;
        if (IsDeletedAccount(email)) return ErrorCodes.AccountDeleted;
        return null;
    }
}
