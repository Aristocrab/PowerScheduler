using NodaTime;

namespace PowerScheduler.Application.Features.Calculations;

public sealed class MergedOutage
{
    public required Guid QueueId { get; init; }

    public required Instant StartsAt { get; init; }

    public required Instant EndsAt { get; init; }
}
