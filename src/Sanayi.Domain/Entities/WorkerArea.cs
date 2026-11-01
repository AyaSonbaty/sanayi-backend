namespace Sanayi.Domain.Entities;

public class WorkerArea
{
    public Guid WorkerId { get; set; }
    public WorkerProfile Worker { get; set; } = null!;
    public Guid AreaId { get; set; }
    public Area Area { get; set; } = null!;
}
