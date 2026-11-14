namespace PowerScheduler.PluginContract;

public interface IScheduleSolver
{
    string Key { get; }

    string DisplayName { get; }

    Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken);
}
