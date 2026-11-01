namespace Sanayi.Domain.Entities;

/// <summary>"الإبلاغ عن مشكلة" on an In Progress booking (cancelling is not allowed then).</summary>
public class BookingReport
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    public Guid ReporterUserId { get; set; }
    public User ReporterUser { get; set; } = null!;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
