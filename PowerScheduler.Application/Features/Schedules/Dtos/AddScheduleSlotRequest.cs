using NodaTime;

namespace PowerScheduler.Application.Features.Schedules.Dtos;

public sealed class AddScheduleSlotRequest
{
    public required Guid QueueId { get; init; }

    public required Instant StartsAt { get; init; }

    public required Instant EndsAt { get; init; }
}
