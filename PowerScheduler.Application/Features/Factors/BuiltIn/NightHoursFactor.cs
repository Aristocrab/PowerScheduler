using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

public sealed class NightHoursFactor : IScheduleFactor
{
    public const string FactorKey = "night-hours";
    public const int NightStartHour = 22;
    public const int NightEndHour = 6;

    public string Key => FactorKey;

    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        [PluginLanguages.Ukrainian] = "Нічні години",
        [PluginLanguages.English] = "Night hours"
    };

    public IReadOnlyDictionary<string, string> DisplayNames => Names;

    public double DefaultWeight => 0.8;

    public Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
    {
        var start = HourSetting(context, NightHoursSettings.StartHourKey, NightStartHour);
        var end = HourSetting(context, NightHoursSettings.EndHourKey, NightEndHour);
        var scores = context.Slots
            .Select(slot => new SlotScore
            {
                SlotIndex = slot.Index,
                Tolerance = IsNight(SlotTime.LocalMidpoint(slot, context.TimeZone).Hour, start, end) ? 1.0 : 0.0
            })
            .ToList();

        return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });
    }

    public static bool IsNight(int hour) => IsNight(hour, NightStartHour, NightEndHour);

    /// <summary>
    /// Whether <paramref name="hour"/> is in the night that starts at <paramref name="start"/> and ends at <paramref name="end"/>.
    /// A night whose end is before its start runs through midnight; one with equal ends is empty.
    /// </summary>
    public static bool IsNight(int hour, int start, int end) =>
        start < end ? hour >= start && hour < end : start > end && (hour >= start || hour < end);

    private static int HourSetting(FactorContext context, string key, int fallback) =>
        (int)Math.Clamp(context.Settings.GetNumber(key) ?? fallback, 0, 23);
}
