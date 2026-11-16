using NodaTime;

namespace PowerScheduler.PluginContract;

public sealed class SchedulingProblem
{
    public required Guid RegionId { get; init; }

    /// <summary>The ISO 3166-2:UA code of the region, like "UA-30" for the city of Kyiv or "UA-46" for Lviv oblast.</summary>
    public required string RegionCode { get; init; }

    /// <summary>The region name in Ukrainian.</summary>
    public required string RegionName { get; init; }

    /// <summary>The region time zone (Europe/Kyiv), for turning slot instants into local time.</summary>
    public required DateTimeZone TimeZone { get; init; }

    /// <summary>The region capacity in MW.</summary>
    public required decimal CapacityMw { get; init; }

    /// <summary>The sum of the load of all queues in MW.</summary>
    public required decimal TotalLoadMw { get; init; }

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
    /// Whether critical consumers may be switched off as a last resort. When false, a solver must never
    /// switch them off, even if the required load then cannot be covered.
    /// </summary>
    public bool AllowCriticalCuts { get; init; } = true;

    /// <summary>
    /// Not used by the generator since schedules are driven by <see cref="RequiredOutageLoadMw"/>; kept so
    /// that existing plugins keep compiling.
    /// </summary>
    public int OutageSlotsPerQueue { get; init; } = 1;

    /// <summary>
    /// Not used by the generator; kept for plugin compatibility. See <see cref="OutageSlotsPerQueue"/>.
    /// </summary>
    public int MaxConcurrentQueues { get; init; } = 1;

    /// <summary>
    /// The settings an administrator set for the plugin this solver belongs to; empty when the plugin declares none.
    /// </summary>
    public PluginSettings Settings { get; init; } = PluginSettings.Empty;
}
