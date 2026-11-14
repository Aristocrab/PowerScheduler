using NodaTime;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

internal static class SlotTime
{
    public static Instant Midpoint(Interval interval) => interval.Start + interval.Duration / 2;

    public static Duration Distance(Instant a, Instant b)
    {
        var difference = a - b;
        return difference < Duration.Zero ? -difference : difference;
    }

    public static LocalDateTime LocalMidpoint(SlotDescriptor slot, DateTimeZone zone) =>
        Midpoint(slot.Interval).InZone(zone).LocalDateTime;
}
