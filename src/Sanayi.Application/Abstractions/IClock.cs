namespace Sanayi.Application.Abstractions;

/// <summary>Current time in UTC. Injected so lockouts and edit windows can be tested.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
