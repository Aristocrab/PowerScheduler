using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Solvers;

public static class SolverSupport
{
    public const double NeutralTolerance = 0.5;

    /// <summary>
    /// Weighted average tolerance per slot position (higher means an outage is better tolerated).
    /// </summary>
    public static double[] CombinedTolerance(SchedulingProblem problem)
    {
        var result = new double[problem.Slots.Count];
        var totalWeight = problem.FactorScores.Sum(f => f.Weight);
        if (totalWeight <= 0)
        {
            Array.Fill(result, NeutralTolerance);
            return result;
        }

        var perFactor = problem.FactorScores
            .Select(f => (f.Weight, Scores: f.Scores.ToDictionary(s => s.SlotIndex, s => s.Tolerance)))
            .ToList();

        for (var position = 0; position < result.Length; position++)
        {
            var slotIndex = problem.Slots[position].Index;
            var sum = 0.0;
            foreach (var (weight, scores) in perFactor)
            {
                sum += weight * (scores.TryGetValue(slotIndex, out var tolerance) ? tolerance : NeutralTolerance);
            }

            result[position] = sum / totalWeight;
        }

        return result;
    }

    /// <summary>
    /// All queues ordered by priority (least important first), then number.
    /// </summary>
    public static IReadOnlyList<QueueDescriptor> QueuesByPriority(SchedulingProblem problem) =>
        problem.Queues
            .OrderBy(q => q.PriorityLevel)
            .ThenBy(q => q.Number)
            .ThenBy(q => q.QueueId)
            .ToList();

    /// <summary>
    /// Critical consumers are switched off only when nothing else can cover the required load.
    /// </summary>
    public static bool IsCritical(QueueDescriptor queue) => queue.PriorityLevel >= (int)ConsumerPriority.Critical;

    public static IReadOnlyList<string> ShortfallWarnings(int shortSlots, decimal requiredMw)
    {
        if (shortSlots == 0)
        {
            return [];
        }

        return
        [
            $"In {shortSlots} slot(s) the required outage load of {requiredMw:0.##} MW could not be covered: "
            + "no queue that may be switched off was left."
        ];
    }
}
