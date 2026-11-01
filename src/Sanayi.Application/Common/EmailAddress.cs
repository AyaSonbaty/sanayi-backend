using System.Net.Mail;

namespace Sanayi.Application.Common;

/// <summary>Email is the login name, so it is always trimmed and lower-cased before any lookup or save.</summary>
public static class EmailAddress
{
    public const int MaxLength = 256;

    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var candidate = input.Trim();
        if (candidate.Length > MaxLength) return false;
        if (candidate.Any(char.IsWhiteSpace)) return false;

        // MailAddress accepts forms like "Name <a@b.com>"; we only want the bare address.
        if (!MailAddress.TryCreate(candidate, out var parsed)) return false;
        if (!string.Equals(parsed.Address, candidate, StringComparison.OrdinalIgnoreCase)) return false;

        var at = candidate.LastIndexOf('@');
        if (at <= 0) return false;
        var local = candidate[..at];
        var domain = candidate[(at + 1)..];

        if (local.Length > 64) return false;                      // RFC 5321 limit for the part before @
        if (!domain.Contains('.')) return false;                  // a@b is valid for MailAddress but useless for us
        if (domain.Contains("..") || domain.StartsWith('.') || domain.EndsWith('.')) return false;
        if (domain.StartsWith('-') || domain.EndsWith('-')) return false;

        normalized = candidate.ToLowerInvariant();
        return true;
    }
}
