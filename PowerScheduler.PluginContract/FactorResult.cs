namespace PowerScheduler.PluginContract;

public sealed class FactorResult
{
    public required string FactorKey { get; init; }

    public required IReadOnlyList<SlotScore> Scores { get; init; }
}
