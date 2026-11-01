using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Common;
using Sanayi.Application.Security;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// Creates, emails and checks the 6-digit one-time codes (verify email, reset password).
/// Rules: valid 10 minutes, 3 wrong attempts, one new code per 60 seconds, usable once, stored hashed.
/// </summary>
public sealed class OtpService
{
    /// <summary>The countdown the app shows before "resend" is enabled again.</summary>
    public static int CooldownSeconds => (int)OtpCode.ResendCooldown.TotalSeconds;

    private readonly SanayiDbContext _db;
    private readonly IClock _clock;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IEmailSender _email;
    private readonly IHostEnvironment _env;
    private readonly ILogger<OtpService> _log;

    public OtpService(
        SanayiDbContext db,
        IClock clock,
        IPasswordHasher<User> hasher,
        IEmailSender email,
        IHostEnvironment env,
        ILogger<OtpService> log)
    {
        _db = db;
        _clock = clock;
        _hasher = hasher;
        _email = email;
        _env = env;
        _log = log;
    }

    /// <summary>
    /// Sends a fresh code, unless one was sent less than 60 seconds ago (then nothing is sent).
    /// Returns the seconds until the next resend is allowed.
    /// </summary>
    public async Task<int> SendAsync(User user, EmailOtpPurpose purpose, CancellationToken ct)
    {
        var now = _clock.UtcNow;

        var latest = await _db.EmailOtps
            .Where(o => o.UserId == user.Id && o.Purpose == purpose)
            .OrderByDescending(o => o.LastSentAt)
            .FirstOrDefaultAsync(ct);

        if (latest is not null)
        {
            var wait = SecondsLeft(latest.LastSentAt, now);
            if (wait > 0) return wait;
        }

        // A new code kills every older unused one.
        var open = await _db.EmailOtps
            .Where(o => o.UserId == user.Id && o.Purpose == purpose && o.ConsumedAt == null)
            .ToListAsync(ct);
        foreach (var old in open) old.ConsumedAt = now;

        var code = OtpCode.Generate();
        _db.EmailOtps.Add(new EmailOtp
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Purpose = purpose,
            CodeHash = _hasher.HashPassword(user, code),
            ExpiresAt = now + OtpCode.ValidFor,
            Attempts = 0,
            LastSentAt = now
        });
        await _db.SaveChangesAsync(ct);

        if (_env.IsDevelopment())
            _log.LogInformation("DEV code for {Email} ({Purpose}): {Code}", user.Email, purpose, code);

        var (subject, html) = EmailTemplates.Otp(purpose, code);
        try
        {
            await _email.SendAsync(user.Email, subject, html, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "Could not send the {Purpose} email to {Email}", purpose, user.Email);
            throw new AppException(503, ErrorCodes.EmailSendFailed);
        }

        return CooldownSeconds;
    }

    /// <summary>
    /// Checks the code the user typed (already normalised to 6 digits). Throws an AppException that carries
    /// attemptsLeft and retryAfterSeconds when it is wrong, expired or out of attempts.
    /// On success it only marks the code as used; the caller saves that together with its own change.
    /// </summary>
    public async Task VerifyAsync(User user, EmailOtpPurpose purpose, string code, CancellationToken ct)
    {
        var now = _clock.UtcNow;

        var latest = await _db.EmailOtps
            .Where(o => o.UserId == user.Id && o.Purpose == purpose)
            .OrderByDescending(o => o.LastSentAt)
            .FirstOrDefaultAsync(ct);

        var retryAfter = latest is null ? 0 : SecondsLeft(latest.LastSentAt, now);

        // No live code (never sent, already used, replaced) or past its 10 minutes.
        if (latest is null || latest.ConsumedAt is not null || now >= latest.ExpiresAt)
            throw OtpError(400, ErrorCodes.OtpExpired, 0, retryAfter);

        if (latest.Attempts >= OtpCode.MaxAttempts)
            throw OtpError(429, ErrorCodes.OtpTooManyAttempts, 0, retryAfter);

        var correct = _hasher.VerifyHashedPassword(user, latest.CodeHash, code) != PasswordVerificationResult.Failed;
        if (!correct)
        {
            latest.Attempts++;
            await _db.SaveChangesAsync(ct);

            var left = Math.Max(0, OtpCode.MaxAttempts - latest.Attempts);
            throw left == 0
                ? OtpError(429, ErrorCodes.OtpTooManyAttempts, 0, retryAfter)
                : OtpError(400, ErrorCodes.OtpInvalid, left, retryAfter);
        }

        latest.ConsumedAt = now;
    }

    /// <summary>The error the app shows when there is no such account: same shape, nothing revealed.</summary>
    public static AppException UnknownAccountError() =>
        OtpError(400, ErrorCodes.OtpInvalid, 0, 0);

    private static int SecondsLeft(DateTime lastSentAt, DateTime now)
    {
        var left = lastSentAt + OtpCode.ResendCooldown - now;
        return left <= TimeSpan.Zero ? 0 : (int)Math.Ceiling(left.TotalSeconds);
    }

    private static AppException OtpError(int status, string code, int attemptsLeft, int retryAfterSeconds) =>
        new(status, code, extensions: new Dictionary<string, object?>
        {
            ["attemptsLeft"] = attemptsLeft,
            ["retryAfterSeconds"] = retryAfterSeconds
        });
}