using Sanayi.Application.Common;
using Sanayi.Domain.Enums;

namespace Sanayi.Infrastructure.Services;

/// <summary>When a photo can be added to a booking request, free of the database so it can be tested alone.</summary>
public static class BookingPhotoRules
{
    /// <summary>The most photos one request can carry.</summary>
    public const int MaxPhotos = 3;

    /// <summary>
    /// The error code that refuses one more photo, or null when it is allowed.
    /// Photos describe the problem to the worker before they answer, so they are only added while the request is Pending.
    /// </summary>
    public static string? RefusalFor(BookingStatus status, int existingPhotos)
    {
        if (status != BookingStatus.Pending) return ErrorCodes.BookingInvalidTransition;
        if (existingPhotos >= MaxPhotos) return ErrorCodes.BookingPhotoLimit;
        return null;
    }
}
