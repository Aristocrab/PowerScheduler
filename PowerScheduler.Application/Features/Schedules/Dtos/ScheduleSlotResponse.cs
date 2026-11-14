using NodaTime;

namespace PowerScheduler.Application.Features.Schedules.Dtos;

public sealed class ScheduleSlotResponse
{
    public required Guid Id { get; init; }

    public required Guid QueueId { get; init; }

    public required Guid GridSectorId { get; init; }

    public required Instant StartsAt { get; init; }

    public required Instant EndsAt { get; init; }

    public required decimal LoadMw { get; init; }
}
