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

    /// <summary>
    /// The load, in MW, that has to be without power in every slot so that the region stays within its
    /// capacity: the total queue load minus the region capacity (never negative).
    /// </summary>
    public decimal RequiredOutageLoadMw { get; init; }

    /// <summary>
    /// Not used by the generator since schedules are driven by <see cref="RequiredOutageLoadMw"/>; kept so
    /// that existing plugins keep compiling.
    /// </summary>
    public int OutageSlotsPerQueue { get; init; } = 1;

    /// <summary>
    /// Not used by the generator; kept for plugin compatibility. See <see cref="OutageSlotsPerQueue"/>.
    /// </summary>
    public int MaxConcurrentQueues { get; init; } = 1;
}
