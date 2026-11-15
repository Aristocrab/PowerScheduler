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
    /// Queues that may be switched off, ordered by priority (least important first), then number.
    /// Critical consumers are never switched off.
    /// </summary>
    public static IReadOnlyList<QueueDescriptor> EligibleQueues(SchedulingProblem problem) =>
        problem.Queues
            .Where(q => q.PriorityLevel < (int)ConsumerPriority.Critical)
            .OrderBy(q => q.PriorityLevel)
            .ThenBy(q => q.Number)
            .ThenBy(q => q.QueueId)
            .ToList();

    public static IReadOnlyList<string> UnmetDemandWarnings(
        IReadOnlyList<QueueDescriptor> queues,
        IReadOnlyDictionary<Guid, int> remaining,
        int requested)
    {
        return queues
            .Where(q => remaining[q.QueueId] > 0)
            .Select(q => $"Queue {q.Number} ({q.QueueId}) received {requested - remaining[q.QueueId]} of {requested} requested outage slot(s).")
            .ToList();
    }
}
