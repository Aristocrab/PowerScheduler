using NodaTime;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities;

/// <summary>
/// The outage schedule of one region for one calendar day. Schedules are produced by the generator only:
/// they are published on creation, finished slots never change, a slot in progress is shortened to the moment
/// of a rebuild, and everything after that moment can be rebuilt.
/// </summary>
public sealed class Schedule : Entity
{
    private readonly List<ScheduleSlot> _slots = [];

    private Schedule()
    {
    }

    public Guid RegionId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Instant StartsAt { get; private set; }

    public Instant EndsAt { get; private set; }

    public ScheduleStatus Status { get; private set; }

    public Instant? PublishedAt { get; private set; }

    public IReadOnlyCollection<ScheduleSlot> Slots => _slots;

    public static Schedule CreatePublished(Guid regionId, string name, Instant startsAt, Instant endsAt, Instant now)
    {
        if (regionId == Guid.Empty)
        {
            throw new DomainException("Region is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Schedule name is required.");
        }

        if (endsAt <= startsAt)
        {
            throw new DomainException("Schedule must end after it starts.");
        }

        return new Schedule
        {
            RegionId = regionId,
            Name = name.Trim(),
            StartsAt = startsAt,
            EndsAt = endsAt,
            Status = ScheduleStatus.Published,
            PublishedAt = now
        };
    }

    /// <summary>
    /// Replaces the outages from <paramref name="from"/> on. Slots that ended earlier are history and stay
    /// untouched; a slot that is in progress at <paramref name="from"/> is shortened to end there.
    /// </summary>
    public void RebuildFrom(Instant from, IEnumerable<PlannedOutage> outages)
    {
        _slots.RemoveAll(slot => slot.StartsAt >= from);
        foreach (var slot in _slots.Where(slot => slot.EndsAt > from))
        {
            slot.EndAt(from);
        }

        foreach (var outage in outages)
        {
            if (outage.StartsAt < from)
            {
                throw new DomainException("A rebuilt slot cannot start in the past.");
            }

            if (outage.StartsAt < StartsAt || outage.EndsAt > EndsAt)
            {
                throw new DomainException("Slot must lie within the schedule period.");
            }

            var slot = ScheduleSlot.Create(
                Id,
                outage.QueueId,
                outage.GridSectorId,
                outage.StartsAt,
                outage.EndsAt,
                outage.LoadMw);

            if (_slots.Any(s => s.QueueId == outage.QueueId && s.Overlaps(outage.StartsAt, outage.EndsAt)))
            {
                throw new DomainException(
                    "The queue already has an outage overlapping this slot.",
                    DomainErrorKind.Conflict);
            }

            _slots.Add(slot);
        }
    }
}
