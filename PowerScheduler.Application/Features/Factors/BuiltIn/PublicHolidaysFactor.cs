using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

/// <summary>
/// Outages are best tolerated on public holidays, when much of the load is off anyway. The holidays are the
/// hardcoded Ukrainian national ones.
/// </summary>
public sealed class PublicHolidaysFactor : IScheduleFactor
{
    public const string FactorKey = "public-holidays";

    public string Key => FactorKey;

    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        [PluginLanguages.Ukrainian] = "Державні свята",
        [PluginLanguages.English] = "Public holidays"
    };

    public IReadOnlyDictionary<string, string> DisplayNames => Names;

    public double DefaultWeight => 0.6;

    public Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
    {
        var scores = context.Slots
            .Select(slot => new SlotScore
            {
                SlotIndex = slot.Index,
                Tolerance = UkrainianHolidays.IsHoliday(SlotTime.LocalMidpoint(slot, context.TimeZone).Date) ? 1.0 : 0.0
            })
            .ToList();

        return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });
    }
}
