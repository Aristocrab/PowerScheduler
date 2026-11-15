using NodaTime;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations;

public static class CalculationSlotGrid
{
    public static IReadOnlyList<SlotDescriptor> Build(Instant start, Instant end, Duration slotLength)
    {
        if (slotLength <= Duration.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(slotLength), "Slot length must be positive.");
        }

        var slots = new List<SlotDescriptor>();
        var cursor = start;
        while (cursor < end)
        {
            var next = Instant.Min(cursor + slotLength, end);
            slots.Add(new SlotDescriptor { Index = slots.Count, Interval = new Interval(cursor, next) });
            cursor = next;
        }

        return slots;
    }
}
