namespace Sanayi.Application.Auth;

// ---- Requests (every field is nullable so a missing field becomes a clean validation error) ----
public sealed record RegisterRequest(
    string? FullName,
    string? Email,
    string? Phone,
    string? Password,
    string? Role,
    bool? AcceptedTerms);

public sealed record VerifyEmailRequest(string? Email, string? Code);

/// <summary>Purpose is "VerifyEmail" or "ResetPassword".</summary>
public sealed record ResendOtpRequest(string? Email, string? Purpose);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record RefreshRequest(string? RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record ForgotPasswordRequest(string? Email);

public sealed record ResetPasswordRequest(string? Email, string? Code, string? NewPassword);

// ---- Responses ----
public sealed record UserDto(
    Guid Id,
    string FullName,
    string Email,
    string? Phone,
    string Role,
    bool EmailConfirmed);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    UserDto User);

/// <summary>"A code was sent (or not, you cannot tell)". The app starts its 00:60 countdown from RetryAfterSeconds.</summary>
public sealed record OtpSentResponse(string Email, int RetryAfterSeconds);