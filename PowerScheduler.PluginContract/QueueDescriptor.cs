namespace PowerScheduler.PluginContract;

public sealed class QueueDescriptor
{
    public required Guid QueueId { get; init; }

    public required Guid GridSectorId { get; init; }

    public required int Number { get; init; }

    public required int PriorityLevel { get; init; }

    public required decimal LoadMw { get; init; }
}
