using Sanayi.Domain.Enums;

namespace Sanayi.Domain.Entities;

public class WorkerProfile
{
    /// <summary>Primary key and foreign key to Users.Id (one profile per worker account).</summary>
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string DisplayName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public int YearsExperience { get; set; }

    /// <summary>"Starting from" price in EGP. Never the final price.</summary>
    public int PriceFrom { get; set; }
    public string? PhotoPath { get; set; }

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Draft;
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? AdminNote { get; set; }
    public string? RejectionReason { get; set; }

    public decimal RatingAvg { get; set; }
    public int RatingCount { get; set; }

    public ICollection<WorkerCategory> Categories { get; set; } = new List<WorkerCategory>();
    public ICollection<WorkerArea> Areas { get; set; } = new List<WorkerArea>();
    public ICollection<WorkerDocument> Documents { get; set; } = new List<WorkerDocument>();
}
