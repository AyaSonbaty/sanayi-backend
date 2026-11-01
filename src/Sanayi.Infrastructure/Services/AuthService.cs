using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Auth;
using Sanayi.Application.Common;
using Sanayi.Application.Security;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    // Checked against when the email does not exist, so "no such account" takes about as long as "wrong password".
    private static readonly string DummyHash =
        new PasswordHasher<User>().HashPassword(new User(), "Dummy-password-1");

    private readonly SanayiDbContext _db;
    private readonly IClock _clock;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ITokenService _tokens;
    private readonly OtpService _otp;

    public AuthService(
        SanayiDbContext db,
        IClock clock,
        IPasswordHasher<User> hasher,
        ITokenService tokens,
        OtpService otp)
    {
        _db = db;
        _clock = clock;
        _hasher = hasher;
        _tokens = tokens;
        _otp = otp;
    }

    // ------------------------------------------------------------------ register

    public async Task<OtpSentResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length == 0) errors["fullName"] = new[] { "required" };
        else if (fullName.Length > 100) errors["fullName"] = new[] { "too_long" };

        var email = string.Empty;
        if (string.IsNullOrWhiteSpace(request.Email)) errors["email"] = new[] { "required" };
        else if (!EmailAddress.TryNormalize(request.Email, out email)) errors["email"] = new[] { "invalid" };

        var phone = string.Empty;
        if (string.IsNullOrWhiteSpace(request.Phone)) errors["phone"] = new[] { "required" };
        else if (!PhoneNumber.TryNormalize(request.Phone, out phone)) errors["phone"] = new[] { "invalid" };

        if (string.IsNullOrEmpty(request.Password)) errors["password"] = new[] { "required" };
        else if (!PasswordPolicy.IsValid(request.Password)) errors["password"] = new[] { "weak" };

        // Only Customer or Worker can register. Admin is seeded.
        if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var role)
            || role is not (UserRole.Customer or UserRole.Worker))
            errors["role"] = new[] { "invalid" };

        if (request.AcceptedTerms != true) errors["terms"] = new[] { "required" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        var now = _clock.UtcNow;
        var user = await FindByEmailAsync(email, ct);

        if (user is not null && user.EmailConfirmed)
            throw AppException.Conflict(ErrorCodes.EmailTaken);

        // An unconfirmed account is someone who registered but never entered the code:
        // we let them register again and simply refresh their data.
        var isNew = user is null;
        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                CreatedAt = now,
                IsActive = true,
                EmailConfirmed = false
            };
            _db.Users.Add(user);
        }

        user.FullName = fullName;
        user.Phone = phone;
        user.Role = role;
        user.PasswordHash = _hasher.HashPassword(user, request.Password!);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (isNew)
        {
            // Someone registered the same email at the very same moment (unique index on Email).
            throw AppException.Conflict(ErrorCodes.EmailTaken);
        }

        var retryAfter = await _otp.SendAsync(user, EmailOtpPurpose.VerifyEmail, ct);
        return new OtpSentResponse(user.Email, retryAfter);
    }

    // -------------------------------------------------------------- verify email

    public async Task<AuthResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct)
    {
        var (email, code) = ReadEmailAndCode(request.Email, request.Code);

        var user = await FindByEmailAsync(email, ct) ?? throw OtpService.UnknownAccountError();
        if (!user.IsActive) throw AppException.Forbidden(ErrorCodes.AccountDisabled);

        await _otp.VerifyAsync(user, EmailOtpPurpose.VerifyEmail, code, ct);
        user.EmailConfirmed = true;

        // One save: the used code, the confirmed email and the new refresh token.
        return await IssueTokensAsync(user, ct);
    }

    // ---------------------------------------------------------------- resend otp

    public async Task<OtpSentResponse> ResendOtpAsync(ResendOtpRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();

        if (!EmailAddress.TryNormalize(request.Email, out var email)) errors["email"] = new[] { "invalid" };

        if (!Enum.TryParse<EmailOtpPurpose>(request.Purpose, ignoreCase: true, out var purpose)
            || !Enum.IsDefined(purpose))
            errors["purpose"] = new[] { "invalid" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        var user = await FindByEmailAsync(email, ct);

        var eligible = user is not null
            && user.IsActive
            && (purpose == EmailOtpPurpose.VerifyEmail ? !user.EmailConfirmed : user.EmailConfirmed);

        if (eligible)
            await TrySendAsync(user!, purpose, ct);

        // Same answer whether or not the account exists.
        return new OtpSentResponse(email, OtpService.CooldownSeconds);
    }

    // --------------------------------------------------------------------- login

    public Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct) =>
        SignInAsync(request, admin: false, ct);

    public Task<AuthResponse> AdminLoginAsync(LoginRequest request, CancellationToken ct) =>
        SignInAsync(request, admin: true, ct);

    private async Task<AuthResponse> SignInAsync(LoginRequest request, bool admin, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Email)) errors["email"] = new[] { "required" };
        if (string.IsNullOrEmpty(request.Password)) errors["password"] = new[] { "required" };
        if (errors.Count > 0) throw AppException.Validation(errors);

        // A malformed email cannot belong to an account: same answer as a wrong password.
        if (!EmailAddress.TryNormalize(request.Email, out var email))
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials);

        var user = await FindByEmailAsync(email, ct);
        if (user is null)
        {
            _hasher.VerifyHashedPassword(new User(), DummyHash, request.Password!);
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials);
        }

        var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password!);
        if (check == PasswordVerificationResult.Failed)
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials);
        if (check == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = _hasher.HashPassword(user, request.Password!);

        // Right password, wrong door: the admin signs in through /auth/admin-login only, everyone else through /auth/login.
        if ((user.Role == UserRole.Admin) != admin)
            throw AppException.Unauthorized(ErrorCodes.InvalidCredentials);

        if (!user.IsActive) throw AppException.Forbidden(ErrorCodes.AccountDisabled);

        if (!user.EmailConfirmed)
        {
            // The password was right but the email was never confirmed: send a fresh code (60 s rule applies)
            // so the verify screen opens with a code already on its way.
            var retryAfter = await TrySendAsync(user, EmailOtpPurpose.VerifyEmail, ct);
            throw new AppException(403, ErrorCodes.EmailNotConfirmed,
                extensions: new Dictionary<string, object?> { ["retryAfterSeconds"] = retryAfter });
        }

        return await IssueTokensAsync(user, ct);
    }

    // ------------------------------------------------------------------- refresh

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw AppException.Unauthorized(ErrorCodes.InvalidRefreshToken);

        var now = _clock.UtcNow;
        var hash = _tokens.HashRefreshToken(request.RefreshToken);

        var token = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        // A token that was already used (revoked) is refused as well: each refresh token works once.
        if (token is null
            || token.RevokedAt is not null
            || token.ExpiresAt <= now
            || !token.User.IsActive
            || !token.User.EmailConfirmed)
            throw AppException.Unauthorized(ErrorCodes.InvalidRefreshToken);

        return await IssueTokensAsync(token.User, ct, replacing: token);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return;

        var hash = _tokens.HashRefreshToken(request.RefreshToken);
        var token = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null, ct);

        if (token is null) return; // already gone: logging out twice is fine

        token.RevokedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    // ----------------------------------------------------------- forgot / reset

    public async Task<OtpSentResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email)) throw AppException.Validation("email", "required");
        if (!EmailAddress.TryNormalize(request.Email, out var email)) throw AppException.Validation("email", "invalid");

        var user = await FindByEmailAsync(email, ct);
        if (user is not null && user.IsActive && user.EmailConfirmed)
            await TrySendAsync(user, EmailOtpPurpose.ResetPassword, ct);

        // Same answer whether or not the account exists (no account enumeration).
        return new OtpSentResponse(email, OtpService.CooldownSeconds);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();

        if (!EmailAddress.TryNormalize(request.Email, out var email)) errors["email"] = new[] { "invalid" };

        var code = OtpCode.Normalize(request.Code);
        if (code is null) errors["code"] = new[] { "invalid" };

        if (string.IsNullOrEmpty(request.NewPassword)) errors["newPassword"] = new[] { "required" };
        else if (!PasswordPolicy.IsValid(request.NewPassword)) errors["newPassword"] = new[] { "weak" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        var user = await FindByEmailAsync(email, ct) ?? throw OtpService.UnknownAccountError();
        if (!user.IsActive) throw AppException.Forbidden(ErrorCodes.AccountDisabled);

        await _otp.VerifyAsync(user, EmailOtpPurpose.ResetPassword, code!, ct);

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword!);
        user.EmailConfirmed = true; // receiving the code proves the mailbox is theirs

        // A new password signs the user out everywhere.
        var now = _clock.UtcNow;
        var active = await _db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var token in active) token.RevokedAt = now;

        await _db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------------ me

    public async Task<UserDto> GetMeAsync(Guid userId, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || !user.IsActive) throw AppException.Unauthorized();
        return ToDto(user);
    }

    // ------------------------------------------------------------------- helpers

    private Task<User?> FindByEmailAsync(string email, CancellationToken ct) =>
        _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    private static (string Email, string Code) ReadEmailAndCode(string? rawEmail, string? rawCode)
    {
        var errors = new Dictionary<string, string[]>();

        if (!EmailAddress.TryNormalize(rawEmail, out var email)) errors["email"] = new[] { "invalid" };

        var code = OtpCode.Normalize(rawCode);
        if (code is null) errors["code"] = new[] { "invalid" };

        if (errors.Count > 0) throw AppException.Validation(errors);
        return (email, code!);
    }

    /// <summary>Sends a code but never lets a mail failure change the answer (it is already logged).</summary>
    private async Task<int> TrySendAsync(User user, EmailOtpPurpose purpose, CancellationToken ct)
    {
        try
        {
            return await _otp.SendAsync(user, purpose, ct);
        }
        catch (AppException ex) when (ex.Code == ErrorCodes.EmailSendFailed)
        {
            return OtpService.CooldownSeconds;
        }
    }

    /// <summary>
    /// Creates the access token and a new refresh token, and saves everything pending on the context.
    /// When "replacing" is given, that old refresh token is retired (rotation).
    /// </summary>
    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken ct, RefreshToken? replacing = null)
    {
        var now = _clock.UtcNow;
        var (accessToken, accessExpires) = _tokens.CreateAccessToken(user, now);
        var (rawRefresh, refreshHash, refreshExpires) = _tokens.CreateRefreshToken(now);

        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAt = now,
            ExpiresAt = refreshExpires
        };
        _db.RefreshTokens.Add(entity);

        if (replacing is not null)
        {
            replacing.RevokedAt = now;
            replacing.ReplacedBy = entity.Id;
        }

        await _db.SaveChangesAsync(ct);

        return new AuthResponse(accessToken, accessExpires, rawRefresh, ToDto(user));
    }

    private static UserDto ToDto(User user) =>
        new(user.Id, user.FullName, user.Email, user.Phone, user.Role.ToString(), user.EmailConfirmed);
}