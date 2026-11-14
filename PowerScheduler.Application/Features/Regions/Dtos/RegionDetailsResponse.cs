using NodaTime;
using PowerScheduler.Application.Features.GridSectors.Dtos;

namespace PowerScheduler.Application.Features.Regions.Dtos;

public sealed class RegionDetailsResponse
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required string Code { get; init; }

    public required Instant CreatedAt { get; init; }

    public required Instant UpdatedAt { get; init; }

    public required IReadOnlyList<GridSectorResponse> GridSectors { get; init; }
}
