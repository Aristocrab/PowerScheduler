namespace PowerScheduler.PluginContract;

public sealed class SchedulingSolution
{
    public required IReadOnlyList<OutageAssignment> Assignments { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
