using NodaTime;

namespace PowerScheduler.PluginContract;

public sealed class ConstraintDescriptor
{
    public required ConstraintKind Kind { get; init; }

    public Guid? QueueId { get; init; }

    public Guid? GridSectorId { get; init; }

    public Duration? Duration { get; init; }

    public decimal? LoadMw { get; init; }
}
