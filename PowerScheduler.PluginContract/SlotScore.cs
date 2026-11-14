namespace PowerScheduler.PluginContract;

public sealed class SlotScore
{
    public required int SlotIndex { get; init; }

    public required double Tolerance { get; init; }
}
