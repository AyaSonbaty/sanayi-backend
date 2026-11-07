using Sanayi.Application.Auth;

namespace Sanayi.Application.Account;

/// <summary>
/// The signed-in user's own data for the "edit data" screen. Same first six fields as
/// <c>GET /me</c>, plus the home area. Email is shown but can never be changed here.
/// </summary>
public sealed record ProfileDto(
    Guid Id,
    string FullName,
    string Email,
    string? Phone,
    string Role,
    bool EmailConfirmed,
    Guid? AreaId);

/// <summary>Everything is nullable on purpose: a missing field becomes a clean 400, not a binding failure.</summary>
public sealed record UpdateProfileRequest(string? FullName, string? Phone, Guid? AreaId);

public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

public interface IAccountService
{
    Task<ProfileDto> GetProfileAsync(Guid userId, CancellationToken ct);

    /// <summary>Customers and workers only (the admin has no edit screen, so the admin gets 403).</summary>
    Task<ProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct);

    /// <summary>
    /// Field errors: <c>currentPassword: incorrect</c>, <c>newPassword: weak | same_as_current</c>.
    /// On success every refresh token of the user is revoked (other devices sign out) and this device
    /// receives a fresh pair, so the person using the app is not logged out.
    /// </summary>
    Task<AuthResponse> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct);
}
