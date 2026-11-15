using NodaTime;

namespace PowerScheduler.Application.Features.Overview.Services;

public sealed class QueueOutageStatus
{
    public required bool IsOutageNow { get; init; }

    public Instant? CurrentOutageEndsAt { get; init; }

    public Instant? NextOutageStartsAt { get; init; }

    /// <summary>
    /// Works out whether a queue is without power at <paramref name="now"/>. Back-to-back or overlapping slots
    /// count as one outage, so the reported end is when power really returns.
    /// </summary>
    public static QueueOutageStatus Resolve(IEnumerable<(Instant StartsAt, Instant EndsAt)> slots, Instant now)
    {
        var ordered = slots.Where(s => s.EndsAt > now).OrderBy(s => s.StartsAt).ToList();

        var currentIndex = ordered.FindIndex(s => s.StartsAt <= now);
        if (currentIndex < 0)
        {
            var next = ordered.Count > 0 ? ordered[0].StartsAt : (Instant?)null;
            return new QueueOutageStatus { IsOutageNow = false, NextOutageStartsAt = next };
        }

        var end = ordered[currentIndex].EndsAt;
        foreach (var slot in ordered.Skip(currentIndex + 1))
        {
            if (slot.StartsAt > end)
            {
                return new QueueOutageStatus
                {
                    IsOutageNow = true,
                    CurrentOutageEndsAt = end,
                    NextOutageStartsAt = slot.StartsAt
                };
            }

            if (slot.EndsAt > end)
            {
                end = slot.EndsAt;
            }
        }

        return new QueueOutageStatus { IsOutageNow = true, CurrentOutageEndsAt = end };
    }
}
