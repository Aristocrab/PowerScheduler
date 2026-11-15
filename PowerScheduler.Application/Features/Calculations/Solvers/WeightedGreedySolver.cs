using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Solvers;

/// <summary>
/// Covers the required outage load in every slot, choosing for each slot the queues that cost the least:
/// where the combined factors say an outage is poorly tolerated, priority protection dominates (the least
/// important consumers are cut first); where it is well tolerated, fairness dominates (the queues that were
/// cut least so far go first). Critical consumers are cut only as a last resort.
/// </summary>
public sealed class WeightedGreedySolver : IScheduleSolver
{
    public const string SolverKey = "weighted-greedy";

    private const double CriticalPenalty = 100;
    private const double MaxPriorityLevel = 3;

    public string Key => SolverKey;

    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        [PluginLanguages.Ukrainian] = "Зважений жадібний алгоритм",
        [PluginLanguages.English] = "Weighted greedy"
    };

    public IReadOnlyDictionary<string, string> DisplayNames => Names;

    public Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken)
    {
        var ordered = SolverSupport.QueuesByPriority(problem)
            .Where(q => problem.AllowCriticalCuts || !SolverSupport.IsCritical(q))
            .ToList();
        var tolerance = SolverSupport.CombinedTolerance(problem);
        var required = problem.RequiredOutageLoadMw;
        var cuts = ordered.ToDictionary(q => q.QueueId, _ => 0);
        var assignments = new List<OutageAssignment>();
        var shortSlots = 0;

        if (required > 0)
        {
            for (var position = 0; position < problem.Slots.Count; position++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var covered = 0m;
                var slot = problem.Slots[position];
                var elapsed = position + 1;

                var ranked = ordered
                    .Select((queue, order) => (Queue: queue, Order: order, Cost: Cost(queue, tolerance[position], cuts[queue.QueueId], elapsed)))
                    .OrderBy(entry => entry.Cost)
                    .ThenBy(entry => entry.Order);

                foreach (var entry in ranked)
                {
                    if (covered >= required)
                    {
                        break;
                    }

                    covered += entry.Queue.LoadMw;
                    cuts[entry.Queue.QueueId]++;
                    assignments.Add(new OutageAssignment { QueueId = entry.Queue.QueueId, SlotIndex = slot.Index });
                }

                if (covered < required)
                {
                    shortSlots++;
                }
            }
        }

        return Task.FromResult(new SchedulingSolution
        {
            Assignments = assignments,
            Warnings = SolverSupport.ShortfallWarnings(shortSlots, required)
        });
    }

    private static double Cost(QueueDescriptor queue, double tolerance, int cuts, int elapsedSlots)
    {
        var protection = queue.PriorityLevel / MaxPriorityLevel * (1 - tolerance) * 2;
        var fairness = (double)cuts / elapsedSlots;
        return protection + fairness + (SolverSupport.IsCritical(queue) ? CriticalPenalty : 0);
    }
}
