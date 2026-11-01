using Microsoft.AspNetCore.Mvc;
using Sanayi.Application.Auth;

namespace Sanayi.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Creates the account (not confirmed yet) and emails a 6-digit code.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<OtpSentResponse>> Register(RegisterRequest request, CancellationToken ct) =>
        Ok(await _auth.RegisterAsync(request, ct));

    /// <summary>Confirms the email with the code and signs the user in.</summary>
    [HttpPost("verify-email")]
    public async Task<ActionResult<AuthResponse>> VerifyEmail(VerifyEmailRequest request, CancellationToken ct) =>
        Ok(await _auth.VerifyEmailAsync(request, ct));

    [HttpPost("resend-otp")]
    public async Task<ActionResult<OtpSentResponse>> ResendOtp(ResendOtpRequest request, CancellationToken ct) =>
        Ok(await _auth.ResendOtpAsync(request, ct));

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Ok(await _auth.LoginAsync(request, ct));

    [HttpPost("admin-login")]
    public async Task<ActionResult<AuthResponse>> AdminLogin(LoginRequest request, CancellationToken ct) =>
        Ok(await _auth.AdminLoginAsync(request, ct));

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken ct) =>
        Ok(await _auth.RefreshAsync(request, ct));

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken ct)
    {
        await _auth.LogoutAsync(request, ct);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    public async Task<ActionResult<OtpSentResponse>> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct) =>
        Ok(await _auth.ForgotPasswordAsync(request, ct));

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        await _auth.ResetPasswordAsync(request, ct);
        return NoContent();
    }
}