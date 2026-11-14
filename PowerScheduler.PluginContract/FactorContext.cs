using NodaTime;

namespace PowerScheduler.PluginContract;

public sealed class FactorContext
{
    public required Guid RegionId { get; init; }

    public required string RegionCode { get; init; }

    public required DateTimeZone TimeZone { get; init; }

    public required Interval Period { get; init; }

    public required IReadOnlyList<SlotDescriptor> Slots { get; init; }
}
