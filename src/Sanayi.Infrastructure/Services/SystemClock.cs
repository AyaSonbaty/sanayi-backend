using Sanayi.Application.Abstractions;

namespace Sanayi.Infrastructure.Services;

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
