using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Account;
using Sanayi.Application.Auth;
using Sanayi.Application.Common;
using Sanayi.Application.Security;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// "Edit data" and "Change password" of the signed-in user. Email is the login name and stays
/// read-only here. A new password is checked with the same policy as registration.
/// </summary>
public sealed class AccountService : IAccountService
{
    private const int MaxNameLength = 100;

    private readonly SanayiDbContext _db;
    private readonly IClock _clock;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ITokenService _tokens;

    public AccountService(
        SanayiDbContext db,
        IClock clock,
        IPasswordHasher<User> hasher,
        ITokenService tokens)
    {
        _db = db;
        _clock = clock;
        _hasher = hasher;
        _tokens = tokens;
    }

    // ------------------------------------------------------------------ read

    public async Task<ProfileDto> GetProfileAsync(Guid userId, CancellationToken ct)
    {
        var user = await LoadActiveUserAsync(userId, track: false, ct);
        return ToDto(user);
    }

    // ----------------------------------------------------------------- update

    public async Task<ProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct)
    {
        var user = await LoadActiveUserAsync(userId, track: true, ct);
        if (user.Role == UserRole.Admin) throw AppException.Forbidden();

        var errors = new Dictionary<string, string[]>();

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length == 0) errors["fullName"] = new[] { "required" };
        else if (fullName.Length > MaxNameLength) errors["fullName"] = new[] { "too_long" };

        var phone = string.Empty;
        if (string.IsNullOrWhiteSpace(request.Phone)) errors["phone"] = new[] { "required" };
        else if (!PhoneNumber.TryNormalize(request.Phone, out phone)) errors["phone"] = new[] { "invalid" };

        if (request.AreaId is Guid areaId && !await _db.Areas.AnyAsync(a => a.Id == areaId, ct))
            errors["areaId"] = new[] { "invalid" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        var oldName = user.FullName;
        user.FullName = fullName;
        user.Phone = phone;
        user.AreaId = request.AreaId;

        // A worker whose public name was never customised keeps following the account name.
        // Not while the file is under review: the profile is locked then (profile_locked).
        if (user.Role == UserRole.Worker)
        {
            var profile = await _db.WorkerProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
            if (profile is not null &&
                profile.VerificationStatus != VerificationStatus.UnderReview &&
                profile.DisplayName == oldName)
            {
                profile.DisplayName = fullName;
            }
        }

        await _db.SaveChangesAsync(ct);
        return ToDto(user);
    }

    // --------------------------------------------------------------- password

    public async Task<AuthResponse> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct)
    {
        var current = request.CurrentPassword ?? string.Empty;
        var next = request.NewPassword ?? string.Empty;

        var errors = new Dictionary<string, string[]>();
        if (current.Length == 0) errors["currentPassword"] = new[] { "required" };

        if (next.Length == 0) errors["newPassword"] = new[] { "required" };
        else if (!PasswordPolicy.IsValid(next)) errors["newPassword"] = new[] { "weak" };

        if (errors.Count > 0) throw AppException.Validation(errors);

        var user = await LoadActiveUserAsync(userId, track: true, ct);

        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, current) == PasswordVerificationResult.Failed)
            throw AppException.Validation("currentPassword", "incorrect");

        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, next) != PasswordVerificationResult.Failed)
            throw AppException.Validation("newPassword", "same_as_current");

        user.PasswordHash = _hasher.HashPassword(user, next);

        var now = _clock.UtcNow;

        // Every other device signs out. This one gets a fresh pair below.
        var active = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var token in active) token.RevokedAt = now;

        var (accessToken, accessExpires) = _tokens.CreateAccessToken(user, now);
        var (rawRefresh, refreshHash, refreshExpires) = _tokens.CreateRefreshToken(now);

        _db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAt = now,
            ExpiresAt = refreshExpires
        });

        await _db.SaveChangesAsync(ct);

        return new AuthResponse(
            accessToken,
            accessExpires,
            rawRefresh,
            new UserDto(user.Id, user.FullName, user.Email, user.Phone, user.Role.ToString(), user.EmailConfirmed));
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>The signed-in account, or 403 when it is gone or switched off.</summary>
    private async Task<User> LoadActiveUserAsync(Guid userId, bool track, CancellationToken ct)
    {
        IQueryable<User> query = _db.Users;
        if (!track) query = query.AsNoTracking();

        var user = await query.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || !user.IsActive) throw AppException.Forbidden();
        return user;
    }

    private static ProfileDto ToDto(User user) =>
        new(user.Id, user.FullName, user.Email ?? string.Empty, user.Phone,
            user.Role.ToString(), user.EmailConfirmed, user.AreaId);
}
