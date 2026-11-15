using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Solvers;

/// <summary>
/// Covers the required outage load in every slot by dealing the queues in rotation, so that outages are
/// shared evenly instead of always hitting the same consumers first. Critical consumers go last.
/// </summary>
public sealed class RoundRobinFairnessSolver : IScheduleSolver
{
    public const string SolverKey = "round-robin-fairness";

    public string Key => SolverKey;

    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        [PluginLanguages.Ukrainian] = "Round-robin fairness",
        [PluginLanguages.English] = "Round-robin fairness"
    };

    public IReadOnlyDictionary<string, string> DisplayNames => Names;

    public Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken)
    {
        var ordered = SolverSupport.QueuesByPriority(problem);
        var regular = ordered.Where(q => !SolverSupport.IsCritical(q)).ToList();
        var critical = ordered.Where(SolverSupport.IsCritical).ToList();
        var lastResort = problem.AllowCriticalCuts ? critical : new List<QueueDescriptor>();
        var required = problem.RequiredOutageLoadMw;
        var assignments = new List<OutageAssignment>();
        var shortSlots = 0;
        var cursor = 0;

        if (required > 0)
        {
            foreach (var slot in problem.Slots)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var covered = 0m;

                for (var tried = 0; tried < regular.Count && covered < required; tried++)
                {
                    var queue = regular[cursor % regular.Count];
                    cursor++;
                    covered += queue.LoadMw;
                    assignments.Add(new OutageAssignment { QueueId = queue.QueueId, SlotIndex = slot.Index });
                }

                foreach (var queue in lastResort)
                {
                    if (covered >= required)
                    {
                        break;
                    }

                    covered += queue.LoadMw;
                    assignments.Add(new OutageAssignment { QueueId = queue.QueueId, SlotIndex = slot.Index });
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
}
