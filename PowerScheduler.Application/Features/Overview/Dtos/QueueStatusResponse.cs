using NodaTime;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Overview.Dtos;

public sealed class QueueStatusResponse
{
    public required Guid QueueId { get; init; }

    public required int Number { get; init; }

    public required string Name { get; init; }

    public required ConsumerPriority Priority { get; init; }

    public required decimal LoadMw { get; init; }

    public required bool IsOutageNow { get; init; }

    public Instant? CurrentOutageEndsAt { get; init; }

    public Instant? NextOutageStartsAt { get; init; }
}
