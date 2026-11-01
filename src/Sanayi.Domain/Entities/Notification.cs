using Sanayi.Domain.Enums;

namespace Sanayi.Domain.Entities;

public class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    public NotificationRefType? RefType { get; set; }
    public Guid? RefId { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
