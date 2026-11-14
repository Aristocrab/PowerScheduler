using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.ConsumerQueues.Dtos;

public sealed class ConsumerQueueResponse
{
    public required Guid Id { get; init; }

    public required Guid RegionId { get; init; }

    public required Guid GridSectorId { get; init; }

    public required int Number { get; init; }

    public required string Name { get; init; }

    public required ConsumerPriority Priority { get; init; }

    public required decimal LoadMw { get; init; }
}
