using NodaTime;

namespace PowerScheduler.Domain.Entities.Shared;

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();

    public Instant CreatedAt { get; internal set; }

    public Instant UpdatedAt { get; internal set; }
}
