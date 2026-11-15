using NodaTime;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations.Solvers;

/// <summary>
/// Tracks tentative assignments (by slot position) and tells whether another one keeps all constraints satisfied.
/// Time-adjacent slots of one queue count as a single outage, matching how results are stored.
/// </summary>
public sealed class ConstraintGuard
{
    private readonly IReadOnlyList<SlotDescriptor> _slots;
    private readonly IReadOnlyList<ConstraintDescriptor> _constraints;
    private readonly Dictionary<Guid, SortedSet<int>> _assigned = [];
    private readonly Dictionary<int, List<QueueDescriptor>> _bySlot = [];

    public ConstraintGuard(SchedulingProblem problem)
    {
        _slots = problem.Slots;
        _constraints = problem.Constraints;
    }

    public int CountAt(int position) => _bySlot.TryGetValue(position, out var queues) ? queues.Count : 0;

    public bool IsAssigned(Guid queueId, int position) =>
        _assigned.TryGetValue(queueId, out var positions) && positions.Contains(position);

    public void Assign(QueueDescriptor queue, int position)
    {
        if (!_assigned.TryGetValue(queue.QueueId, out var positions))
        {
            positions = [];
            _assigned[queue.QueueId] = positions;
        }

        positions.Add(position);

        if (!_bySlot.TryGetValue(position, out var queues))
        {
            queues = [];
            _bySlot[position] = queues;
        }

        queues.Add(queue);
    }

    public bool CanAssign(QueueDescriptor queue, int position)
    {
        if (IsAssigned(queue.QueueId, position))
        {
            return false;
        }

        var positions = _assigned.TryGetValue(queue.QueueId, out var existing)
            ? new SortedSet<int>(existing)
            : [];
        positions.Add(position);
        var runs = BuildRuns(positions);

        foreach (var constraint in _constraints)
        {
            switch (constraint.Kind)
            {
                case ConstraintKind.MaxOutageDuration when AppliesTo(constraint, queue):
                    var maxLength = constraint.Duration ?? Duration.MaxValue;
                    if (runs.Any(r => r.End - r.Start > maxLength))
                    {
                        return false;
                    }

                    break;
                case ConstraintKind.MinGapBetweenOutages when AppliesTo(constraint, queue):
                    var minGap = constraint.Duration ?? Duration.Zero;
                    for (var i = 1; i < runs.Count; i++)
                    {
                        if (runs[i].Start - runs[i - 1].End < minGap)
                        {
                            return false;
                        }
                    }

                    break;
                case ConstraintKind.MaxConcurrentLoad
                    when constraint.GridSectorId is null || constraint.GridSectorId == queue.GridSectorId:
                    var maxLoad = constraint.LoadMw ?? decimal.MaxValue;
                    var load = queue.LoadMw;
                    if (_bySlot.TryGetValue(position, out var concurrent))
                    {
                        load += concurrent
                            .Where(q => constraint.GridSectorId is null || q.GridSectorId == constraint.GridSectorId)
                            .Sum(q => q.LoadMw);
                    }

                    if (load > maxLoad)
                    {
                        return false;
                    }

                    break;
            }
        }

        return true;
    }

    private static bool AppliesTo(ConstraintDescriptor constraint, QueueDescriptor queue) =>
        (constraint.QueueId is null || constraint.QueueId == queue.QueueId)
        && (constraint.GridSectorId is null || constraint.GridSectorId == queue.GridSectorId);

    private List<(Instant Start, Instant End)> BuildRuns(SortedSet<int> positions)
    {
        var runs = new List<(Instant Start, Instant End)>();

        foreach (var position in positions)
        {
            var interval = _slots[position].Interval;
            if (runs.Count > 0 && runs[^1].End == interval.Start)
            {
                runs[^1] = (runs[^1].Start, interval.End);
            }
            else
            {
                runs.Add((interval.Start, interval.End));
            }
        }

        return runs;
    }
}
