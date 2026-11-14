namespace PowerScheduler.Application.Features.GridSectors.Dtos;

public sealed class GridSectorResponse
{
    public required Guid Id { get; init; }

    public required Guid RegionId { get; init; }

    public required string Name { get; init; }

    public required decimal CapacityMw { get; init; }
}
