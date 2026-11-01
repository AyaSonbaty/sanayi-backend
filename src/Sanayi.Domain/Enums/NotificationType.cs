namespace Sanayi.Domain.Enums;

public enum NotificationType
{
    BookingCreated = 1,
    BookingAccepted = 2,
    BookingRejected = 3,
    BookingCancelled = 4,
    BookingStarted = 5,
    BookingCompleted = 6,
    ReportReceived = 7,
    VerificationApproved = 8,
    VerificationNeedsCorrection = 9,
    VerificationRejected = 10,
    NewVerificationSubmission = 11,
    ReviewReceived = 12
}

/// <summary>What a notification points to, so a tap can open the related screen.</summary>
public enum NotificationRefType
{
    Booking = 1,
    Verification = 2
}
