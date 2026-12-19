namespace Sanayi.Domain.Entities;

/// <summary>
/// A photo of the problem that the customer attached to a booking request (up to 3).
/// Only the customer, and the worker of that booking, can open it.
/// </summary>
public class BookingPhoto
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    /// <summary>Path relative to the uploads root. Files live outside wwwroot and are never public.</summary>
    public string FilePath { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public int SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
}
