using Sanayi.Domain.Enums;

namespace Sanayi.Domain.Entities;

public class Booking
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }
    public User Customer { get; set; } = null!;

    /// <summary>Worker account id (Users.Id), which is also the WorkerProfiles key.</summary>
    public Guid WorkerId { get; set; }
    public WorkerProfile Worker { get; set; } = null!;

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public Guid AreaId { get; set; }
    public Area Area { get; set; } = null!;

    public string Address { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>The time the customer asked for (UTC). A request, not guaranteed until accepted.</summary>
    public DateTime RequestedAt { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public string? RejectReason { get; set; }
    public string? CancelReason { get; set; }
    public Guid? CancelledByUserId { get; set; }
    public User? CancelledByUser { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Optimistic concurrency token so two simultaneous taps cannot both win.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<BookingEvent> Events { get; set; } = new List<BookingEvent>();
    public ICollection<BookingReport> Reports { get; set; } = new List<BookingReport>();
    public ICollection<BookingPhoto> Photos { get; set; } = new List<BookingPhoto>();
    public Review? Review { get; set; }
}
