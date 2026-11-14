using NodaTime;

namespace PowerScheduler.Application.Features.Schedules.Dtos;

public sealed class CreateScheduleRequest
{
    public required Guid RegionId { get; init; }

    public required string Name { get; init; }

    public required Instant StartsAt { get; init; }

    public required Instant EndsAt { get; init; }
}
