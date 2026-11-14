namespace PowerScheduler.PluginContract;

public sealed class OutageAssignment
{
    public required Guid QueueId { get; init; }

    public required int SlotIndex { get; init; }
}
