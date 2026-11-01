namespace Sanayi.Application.Auth;

public interface IAuthService
{
    Task<OtpSentResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<AuthResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct);
    Task<OtpSentResponse> ResendOtpAsync(ResendOtpRequest request, CancellationToken ct);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResponse> AdminLoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct);
    Task LogoutAsync(LogoutRequest request, CancellationToken ct);
    Task<OtpSentResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);
    Task<UserDto> GetMeAsync(Guid userId, CancellationToken ct);
}