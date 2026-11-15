using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Solvers;

/// <summary>
/// Picks the best tolerated slots and deals the queues across them in rotation, so that outages are
/// shared evenly instead of always hitting the same consumers first.
/// </summary>
public sealed class RoundRobinFairnessSolver : IScheduleSolver
{
    public const string SolverKey = "round-robin-fairness";

    public string Key => SolverKey;

    public string DisplayName => "Round-robin fairness";

    public Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken)
    {
        var queues = SolverSupport.EligibleQueues(problem);
        var assignments = new List<OutageAssignment>();
        var remaining = queues.ToDictionary(q => q.QueueId, _ => problem.OutageSlotsPerQueue);

        if (queues.Count > 0 && problem.Slots.Count > 0)
        {
            var tolerance = SolverSupport.CombinedTolerance(problem);
            var guard = new ConstraintGuard(problem);

            var totalDemand = (long)queues.Count * problem.OutageSlotsPerQueue;
            var slotsNeeded = (int)Math.Min(
                problem.Slots.Count,
                Math.Ceiling((double)totalDemand / problem.MaxConcurrentQueues));

            var chosen = Enumerable.Range(0, problem.Slots.Count)
                .OrderByDescending(position => tolerance[position])
                .ThenBy(position => position)
                .Take(slotsNeeded)
                .Order();

            var cursor = 0;
            foreach (var position in chosen)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var placed = 0;
                for (var tried = 0; tried < queues.Count && placed < problem.MaxConcurrentQueues; tried++)
                {
                    var queue = queues[cursor % queues.Count];
                    cursor++;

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
        }

        return Task.FromResult(new SchedulingSolution
        {
            Assignments = assignments,
            Warnings = SolverSupport.UnmetDemandWarnings(queues, remaining, problem.OutageSlotsPerQueue)
        });
    }
}
