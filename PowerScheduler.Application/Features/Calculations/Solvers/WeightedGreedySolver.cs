using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Solvers;

/// <summary>
/// Places outages into the slots where they are best tolerated, giving queues with the most unmet demand
/// (and the least important consumers) precedence.
/// </summary>
public sealed class WeightedGreedySolver : IScheduleSolver
{
    public const string SolverKey = "weighted-greedy";

    public string Key => SolverKey;

    public string DisplayName => "Weighted greedy";

    public Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken)
    {
        var queues = SolverSupport.EligibleQueues(problem);
        var tolerance = SolverSupport.CombinedTolerance(problem);
        var guard = new ConstraintGuard(problem);
        var remaining = queues.ToDictionary(q => q.QueueId, _ => problem.OutageSlotsPerQueue);
        var assignments = new List<OutageAssignment>();

        var rankedPositions = Enumerable.Range(0, problem.Slots.Count)
            .OrderByDescending(position => tolerance[position])
            .ThenBy(position => position);

        foreach (var position in rankedPositions)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (remaining.Values.All(value => value == 0))
            {
                break;
            }

            var placed = 0;
            foreach (var queue in queues.OrderByDescending(q => remaining[q.QueueId]))
            {
                if (placed >= problem.MaxConcurrentQueues)
                {
                    break;
                }

                if (remaining[queue.QueueId] == 0 || !guard.CanAssign(queue, position))
                {
                    continue;
                }

                guard.Assign(queue, position);
                remaining[queue.QueueId]--;
                placed++;
                assignments.Add(new OutageAssignment
                {
                    QueueId = queue.QueueId,
                    SlotIndex = problem.Slots[position].Index
                });
            }
        }

        return Task.FromResult(new SchedulingSolution
        {
            Assignments = assignments,
            Warnings = SolverSupport.UnmetDemandWarnings(queues, remaining, problem.OutageSlotsPerQueue)
        });
    }
}
