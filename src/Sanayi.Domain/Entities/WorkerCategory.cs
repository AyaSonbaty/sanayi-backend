namespace Sanayi.Domain.Entities;

public class WorkerCategory
{
    public Guid WorkerId { get; set; }
    public WorkerProfile Worker { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}
