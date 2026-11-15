using NodaTime;

namespace PowerScheduler.Application.Features.Overview.Dtos;

public sealed class OverviewResponse
{
    public required Instant GeneratedAt { get; init; }

    public required int RegionCount { get; init; }

    public required int GridSectorCount { get; init; }

    public required int ConsumerQueueCount { get; init; }

    public required int PublishedScheduleCount { get; init; }

    public required int QueuesWithoutPowerNow { get; init; }

    public required int EnabledFactorCount { get; init; }

    public required int AvailableSolverCount { get; init; }
}
