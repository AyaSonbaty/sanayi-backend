namespace Sanayi.Domain.Entities;

public class Review
{
    public Guid Id { get; set; }

    /// <summary>Unique: one review per completed booking.</summary>
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    public Guid CustomerId { get; set; }
    public User Customer { get; set; } = null!;

    public Guid WorkerId { get; set; }
    public WorkerProfile Worker { get; set; } = null!;

    /// <summary>1 to 5.</summary>
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
