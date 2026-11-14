namespace PowerScheduler.PluginContract;

public sealed class WeightedFactorScores
{
    public required string FactorKey { get; init; }

    public required double Weight { get; init; }

    public required IReadOnlyList<SlotScore> Scores { get; init; }
}
