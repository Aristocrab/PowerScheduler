namespace PowerScheduler.Application.Features.Overview.Dtos;

public sealed class SectorMapResponse
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required decimal CapacityMw { get; init; }

    public required decimal OutageLoadMw { get; init; }

    public required IReadOnlyList<QueueStatusResponse> Queues { get; init; }
}
