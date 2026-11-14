using NodaTime;

namespace PowerScheduler.PluginContract;

public sealed class SlotDescriptor
{
    public required int Index { get; init; }

    public required Interval Interval { get; init; }
}
