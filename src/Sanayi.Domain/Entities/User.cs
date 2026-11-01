using Sanayi.Domain.Enums;

namespace Sanayi.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;

    /// <summary>Login name. Stored trimmed and lower-case. Unique.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Contact phone, stored as +20XXXXXXXXXX. Shown to the other party only after a booking is Accepted. Null only for Admin.</summary>
    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    /// <summary>False until the 6-digit email code is entered. Login is refused while false.</summary>
    public bool EmailConfirmed { get; set; }

    public Guid? AreaId { get; set; }
    public Area? Area { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public WorkerProfile? WorkerProfile { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<EmailOtp> EmailOtps { get; set; } = new List<EmailOtp>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
