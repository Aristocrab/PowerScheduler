namespace PowerScheduler.Application.Features.GridSectors.Dtos;

public sealed class UpdateGridSectorRequest
{
    public required string Name { get; init; }

    public required decimal CapacityMw { get; init; }
}
