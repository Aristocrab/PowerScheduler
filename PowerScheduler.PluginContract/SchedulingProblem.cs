using NodaTime;

namespace PowerScheduler.PluginContract;

public sealed class SchedulingProblem
{
    public required Guid RegionId { get; init; }

    public required Interval Period { get; init; }

    public required IReadOnlyList<SlotDescriptor> Slots { get; init; }

    public required IReadOnlyList<QueueDescriptor> Queues { get; init; }

    public required IReadOnlyList<ConstraintDescriptor> Constraints { get; init; }

    public required IReadOnlyList<WeightedFactorScores> FactorScores { get; init; }

    public int OutageSlotsPerQueue { get; init; } = 1;

    public int MaxConcurrentQueues { get; init; } = 1;
}
