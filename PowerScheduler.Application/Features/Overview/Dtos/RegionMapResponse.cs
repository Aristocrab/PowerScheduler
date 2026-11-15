using NodaTime;

namespace PowerScheduler.Application.Features.Overview.Dtos;

public sealed class RegionMapResponse
{
    public required Guid RegionId { get; init; }

    public required string Name { get; init; }

    public required string Code { get; init; }

    public required Instant GeneratedAt { get; init; }

    public required int QueuesWithoutPowerNow { get; init; }

    public required IReadOnlyList<SectorMapResponse> Sectors { get; init; }
}
