using NodaTime;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

public sealed class ScheduleSlot : Entity
{
    private ScheduleSlot()
    {
    }

    public Guid ScheduleId { get; private set; }

    public Guid QueueId { get; private set; }

    public Guid GridSectorId { get; private set; }

    public Instant StartsAt { get; private set; }

    public Instant EndsAt { get; private set; }

    public decimal LoadMw { get; private set; }

    public Duration Length => EndsAt - StartsAt;

    public bool Overlaps(Instant startsAt, Instant endsAt) => StartsAt < endsAt && startsAt < EndsAt;

    internal static ScheduleSlot Create(
        Guid scheduleId,
        Guid queueId,
        Guid gridSectorId,
        Instant startsAt,
        Instant endsAt,
        decimal loadMw)
    {
        if (endsAt <= startsAt)
        {
            throw new DomainException("Slot must end after it starts.");
        }

        if (loadMw < 0)
        {
            throw new DomainException("Slot load cannot be negative.");
        }

        return new ScheduleSlot
        {
            ScheduleId = scheduleId,
            QueueId = queueId,
            GridSectorId = gridSectorId,
            StartsAt = startsAt,
            EndsAt = endsAt,
            LoadMw = loadMw
        };
    }
}
