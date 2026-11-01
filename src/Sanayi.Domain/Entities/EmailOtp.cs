using Sanayi.Domain.Enums;

namespace Sanayi.Domain.Entities;

/// <summary>
/// A one-time 6-digit code sent by email (verify the address, or reset the password).
/// Only the hash is stored. Valid 10 minutes, max 3 wrong attempts, resend cooldown 60 s.
/// </summary>
public class EmailOtp
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public EmailOtpPurpose Purpose { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }

    /// <summary>Wrong attempts so far. At 3 the code is dead and a new one must be requested.</summary>
    public int Attempts { get; set; }

    /// <summary>Set when the code was used successfully (a code works only once).</summary>
    public DateTime? ConsumedAt { get; set; }

    /// <summary>When the email was last sent, used for the 60-second resend cooldown.</summary>
    public DateTime LastSentAt { get; set; }
}
