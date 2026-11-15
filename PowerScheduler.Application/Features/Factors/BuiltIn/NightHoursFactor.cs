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
        var scores = context.Slots
            .Select(slot => new SlotScore
            {
                SlotIndex = slot.Index,
                Tolerance = IsNight(SlotTime.LocalMidpoint(slot, context.TimeZone).Hour) ? 1.0 : 0.0
            })
            .ToList();

        return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });
    }

    public static bool IsNight(int hour) => hour >= NightStartHour || hour < NightEndHour;
}
