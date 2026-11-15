using NodaTime;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

/// <summary>
/// One outage produced by the generator: a queue that is without power for a period.
/// </summary>
public sealed class PlannedOutage : ValueObject
{
    public PlannedOutage(Guid queueId, Guid gridSectorId, Instant startsAt, Instant endsAt, decimal loadMw)
    {
        QueueId = queueId;
        GridSectorId = gridSectorId;
        StartsAt = startsAt;
        EndsAt = endsAt;
        LoadMw = loadMw;
    }

    public Guid QueueId { get; }

    public Guid GridSectorId { get; }

    public Instant StartsAt { get; }

    public Instant EndsAt { get; }

    public decimal LoadMw { get; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return QueueId;
        yield return GridSectorId;
        yield return StartsAt;
        yield return EndsAt;
        yield return LoadMw;
    }
}
