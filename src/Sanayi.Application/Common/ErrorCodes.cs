namespace Sanayi.Application.Common;

/// <summary>
/// Stable machine codes returned in ProblemDetails.code. The app maps each one to Arabic/English
/// text from its ARB files; the API never sends UI copy.
/// </summary>
public static class ErrorCodes
{
    // Generic
    public const string ValidationFailed = "validation_failed";
    public const string Unauthorized = "unauthorized";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string ServerError = "server_error";

    // Auth
    public const string InvalidCredentials = "invalid_credentials";
    public const string EmailTaken = "email_taken";
    public const string EmailNotConfirmed = "email_not_confirmed";
    public const string AccountDisabled = "account_disabled";
    public const string InvalidRefreshToken = "invalid_refresh_token";
    public const string EmailSendFailed = "email_send_failed";

    // Account deletion and request limits
    public const string AccountHasActiveBookings = "account_has_active_bookings";
    public const string TooManyRequests = "too_many_requests";

    // One-time email code (responses also carry attemptsLeft / retryAfterSeconds)
    public const string OtpInvalid = "otp_invalid";
    public const string OtpExpired = "otp_expired";
    public const string OtpTooManyAttempts = "otp_too_many_attempts";
    public const string OtpResendTooSoon = "otp_resend_too_soon";

    // Worker profile and verification
    public const string ProfileLocked = "profile_locked";
    public const string VerificationIncomplete = "verification_incomplete";
    public const string VerificationInvalidState = "verification_invalid_state";

    // Workers and bookings
    public const string WorkerNotAvailable = "worker_not_available";
    public const string BookingInvalidTransition = "booking_invalid_transition";
    public const string BookingPhotoLimit = "booking_photo_limit";

    // Admin moderation: a deleted account cannot be suspended or restored
    public const string AccountDeleted = "account_deleted";

    // Reviews
    public const string ReviewNotAllowed = "review_not_allowed";
    public const string ReviewAlreadyExists = "review_already_exists";
    public const string ReviewEditExpired = "review_edit_expired";

    // Files
    public const string FileTooLarge = "file_too_large";
    public const string FileTypeInvalid = "file_type_invalid";
}
