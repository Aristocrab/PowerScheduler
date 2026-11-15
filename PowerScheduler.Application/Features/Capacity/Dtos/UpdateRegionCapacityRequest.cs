namespace PowerScheduler.Application.Features.Capacity.Dtos;

public sealed class UpdateRegionCapacityRequest
{
    /// <summary>
    /// The new capacity in MW, or null to clear it.
    /// </summary>
    public decimal? CapacityMw { get; init; }
}
