using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations;

public static class OutageMerger
{
    /// <summary>
    /// Merges consecutive time-adjacent assignments of the same queue into single outages.
    /// </summary>
    public static IReadOnlyList<MergedOutage> Merge(
        IEnumerable<OutageAssignment> assignments,
        IReadOnlyList<SlotDescriptor> slots)
    {
        var intervals = slots.ToDictionary(s => s.Index, s => s.Interval);
        var outages = new List<MergedOutage>();

        foreach (var queue in assignments.GroupBy(a => a.QueueId))
        {
            var ordered = queue.Select(a => a.SlotIndex).Distinct().Order().ToList();

            var runStart = intervals[ordered[0]].Start;
            var runEnd = intervals[ordered[0]].End;

            foreach (var index in ordered.Skip(1))
            {
                var interval = intervals[index];
                if (interval.Start == runEnd)
                {
                    runEnd = interval.End;
                    continue;
                }

                outages.Add(new MergedOutage { QueueId = queue.Key, StartsAt = runStart, EndsAt = runEnd });
                runStart = interval.Start;
                runEnd = interval.End;
            }

            outages.Add(new MergedOutage { QueueId = queue.Key, StartsAt = runStart, EndsAt = runEnd });
        }

        return outages.OrderBy(o => o.StartsAt).ThenBy(o => o.QueueId).ToList();
    }
}
