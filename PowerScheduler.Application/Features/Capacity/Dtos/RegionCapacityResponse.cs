namespace PowerScheduler.Application.Features.Capacity.Dtos;

public sealed class RegionCapacityResponse
{
    public required Guid RegionId { get; init; }

    public required string Name { get; init; }

    public required string Code { get; init; }

    /// <summary>
    /// Sum of the loads of all consumer queues of the region, in MW.
    /// </summary>
    public required decimal TotalLoadMw { get; init; }

    /// <summary>
    /// The power the region can supply, in MW; null when not set (no schedules are generated).
    /// </summary>
    public decimal? CapacityMw { get; init; }

    /// <summary>
    /// The load that has to be switched off to stay within the capacity; null when the capacity is not set.
    /// </summary>
    public decimal? DeficitMw { get; init; }
}
