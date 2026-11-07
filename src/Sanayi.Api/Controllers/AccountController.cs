using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Api.Extensions;
using Sanayi.Application.Account;
using Sanayi.Application.Auth;

namespace Sanayi.Api.Controllers;

/// <summary>
/// Settings of the signed-in user. <c>GET /me</c> (MeController) and the auth endpoints
/// (AuthController) are not touched: these actions use other verbs or other paths.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly IAccountService _account;

    public AccountController(IAccountService account) => _account = account;

    /// <summary>The data behind "edit data": name, phone, area. Email is shown but read-only.</summary>
    [HttpGet("me/profile")]
    public async Task<ActionResult<ProfileDto>> GetProfile(CancellationToken ct) =>
        Ok(await _account.GetProfileAsync(User.GetUserId(), ct));

    [HttpPut("me")]
    public async Task<ActionResult<ProfileDto>> UpdateProfile(UpdateProfileRequest request, CancellationToken ct) =>
        Ok(await _account.UpdateProfileAsync(User.GetUserId(), request, ct));

    /// <summary>Answers with a fresh token pair for this device; every other device is signed out.</summary>
    [HttpPost("auth/change-password")]
    public async Task<ActionResult<AuthResponse>> ChangePassword(ChangePasswordRequest request, CancellationToken ct) =>
        Ok(await _account.ChangePasswordAsync(User.GetUserId(), request, ct));
}
