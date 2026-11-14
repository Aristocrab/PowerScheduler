namespace PowerScheduler.Application.Features.GridSectors.Dtos;

public sealed class CreateGridSectorRequest
{
    public required Guid RegionId { get; init; }

    public required string Name { get; init; }

    public required decimal CapacityMw { get; init; }
}
