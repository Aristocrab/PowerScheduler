using NodaTime;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

public sealed class DayTypeFactor : IScheduleFactor
{
    public const string FactorKey = "day-type";

    public string Key => FactorKey;

    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        [PluginLanguages.Ukrainian] = "Тип дня",
        [PluginLanguages.English] = "Day type"
    };

    public IReadOnlyDictionary<string, string> DisplayNames => Names;

    public double DefaultWeight => 0.5;

    public Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
    {
        var scores = context.Slots
            .Select(slot => new SlotScore
            {
                SlotIndex = slot.Index,
                Tolerance = IsWeekend(SlotTime.LocalMidpoint(slot, context.TimeZone).DayOfWeek) ? 1.0 : 0.0
            })
            .ToList();

        return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });
    }

    public static bool IsWeekend(IsoDayOfWeek day) => day is IsoDayOfWeek.Saturday or IsoDayOfWeek.Sunday;
}
