using System.Globalization;
using NodaTime;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities;

public sealed class Schedule : Entity
{
    private readonly List<ScheduleSlot> _slots = [];
    private readonly List<ScheduleConstraint> _constraints = [];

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

    public IReadOnlyCollection<ScheduleConstraint> Constraints => _constraints;

    public IReadOnlyList<ConstraintViolation> Violations => FindViolations();

    public static Schedule Create(Guid regionId, string name, Instant startsAt, Instant endsAt)
    {
        if (regionId == Guid.Empty)
        {
            throw new DomainException("Region is required.");
        }

        if (endsAt <= startsAt)
        {
            throw new DomainException("Schedule must end after it starts.");
        }

        var schedule = new Schedule
        {
            RegionId = regionId,
            StartsAt = startsAt,
            EndsAt = endsAt,
            Status = ScheduleStatus.Draft
        };
        schedule.SetName(name);
        return schedule;
    }

    public void Rename(string name)
    {
        EnsureDraft();
        SetName(name);
    }

    public ScheduleSlot AddSlot(Guid queueId, Guid gridSectorId, Instant startsAt, Instant endsAt, decimal loadMw)
    {
        EnsureDraft();

        if (startsAt < StartsAt || endsAt > EndsAt)
        {
            throw new DomainException("Slot must lie within the schedule period.");
        }

        var slot = ScheduleSlot.Create(Id, queueId, gridSectorId, startsAt, endsAt, loadMw);

        if (_slots.Any(s => s.QueueId == queueId && s.Overlaps(startsAt, endsAt)))
        {
            throw new DomainException(
                "The queue already has an outage overlapping this slot.",
                DomainErrorKind.Conflict);
        }

        _slots.Add(slot);
        return slot;
    }

    public void RemoveSlot(Guid slotId)
    {
        EnsureDraft();
        var slot = _slots.FirstOrDefault(s => s.Id == slotId)
            ?? throw new DomainException("Schedule slot not found.");
        _slots.Remove(slot);
    }

    public void ClearSlots()
    {
        EnsureDraft();
        _slots.Clear();
    }

    public ScheduleConstraint AddConstraint(
        ScheduleConstraintKind kind,
        Guid? queueId,
        Guid? gridSectorId,
        Duration? durationLimit,
        decimal? loadLimitMw)
    {
        EnsureDraft();
        var constraint = ScheduleConstraint.Create(Id, kind, queueId, gridSectorId, durationLimit, loadLimitMw);
        _constraints.Add(constraint);
        return constraint;
    }

    public void RemoveConstraint(Guid constraintId)
    {
        EnsureDraft();
        var constraint = _constraints.FirstOrDefault(c => c.Id == constraintId)
            ?? throw new DomainException("Schedule constraint not found.");
        _constraints.Remove(constraint);
    }

    public IReadOnlyList<ConstraintViolation> FindViolations()
    {
        var violations = new List<ConstraintViolation>();

        foreach (var constraint in _constraints)
        {
            switch (constraint.Kind)
            {
                case ScheduleConstraintKind.MaxOutageDuration:
                    CheckMaxDuration(constraint, violations);
                    break;
                case ScheduleConstraintKind.MinGapBetweenOutages:
                    CheckMinGap(constraint, violations);
                    break;
                case ScheduleConstraintKind.MaxConcurrentLoad:
                    CheckMaxConcurrentLoad(constraint, violations);
                    break;
            }
        }

        return violations;
    }

    public void Publish(Instant now)
    {
        EnsureDraft();

        if (_slots.Count == 0)
        {
            throw new DomainException("A schedule without outage slots cannot be published.");
        }

        var violations = FindViolations();
        if (violations.Count > 0)
        {
            throw new DomainException(
                $"The schedule violates {violations.Count} constraint(s) and cannot be published.",
                DomainErrorKind.Conflict);
        }

        Status = ScheduleStatus.Published;
        PublishedAt = now;
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Schedule name is required.");
        }

        Name = name.Trim();
    }

    private void EnsureDraft()
    {
        if (Status != ScheduleStatus.Draft)
        {
            throw new DomainException("A published schedule cannot be modified.", DomainErrorKind.Conflict);
        }
    }

    private IEnumerable<ScheduleSlot> SlotsInScope(ScheduleConstraint constraint) =>
        _slots.Where(s => (constraint.QueueId is null || s.QueueId == constraint.QueueId)
                          && (constraint.GridSectorId is null || s.GridSectorId == constraint.GridSectorId));

    private void CheckMaxDuration(ScheduleConstraint constraint, List<ConstraintViolation> violations)
    {
        var limit = constraint.DurationLimit ?? Duration.MaxValue;

        foreach (var slot in SlotsInScope(constraint).Where(s => s.Length > limit))
        {
            violations.Add(new ConstraintViolation(
                constraint.Id,
                constraint.Kind,
                FormattableString.Invariant(
                    $"Outage of queue {slot.QueueId} lasts {slot.Length.TotalMinutes:0.##} min, above the {limit.TotalMinutes:0.##} min limit.")));
        }
    }

    private void CheckMinGap(ScheduleConstraint constraint, List<ConstraintViolation> violations)
    {
        var limit = constraint.DurationLimit ?? Duration.Zero;

        foreach (var queueSlots in SlotsInScope(constraint).GroupBy(s => s.QueueId))
        {
            var ordered = queueSlots.OrderBy(s => s.StartsAt).ToList();
            for (var i = 1; i < ordered.Count; i++)
            {
                var gap = ordered[i].StartsAt - ordered[i - 1].EndsAt;
                if (gap < limit)
                {
                    violations.Add(new ConstraintViolation(
                        constraint.Id,
                        constraint.Kind,
                        FormattableString.Invariant(
                            $"Queue {queueSlots.Key} has only {gap.TotalMinutes:0.##} min between outages, below the {limit.TotalMinutes:0.##} min minimum.")));
                }
            }
        }
    }

    private void CheckMaxConcurrentLoad(ScheduleConstraint constraint, List<ConstraintViolation> violations)
    {
        var limit = constraint.LoadLimitMw ?? decimal.MaxValue;
        var scoped = SlotsInScope(constraint).ToList();

        var peak = 0m;
        var peakAt = default(Instant);
        foreach (var start in scoped.Select(s => s.StartsAt).Distinct())
        {
            var load = scoped.Where(s => s.StartsAt <= start && start < s.EndsAt).Sum(s => s.LoadMw);
            if (load > peak)
            {
                peak = load;
                peakAt = start;
            }
        }

        if (peak > limit)
        {
            violations.Add(new ConstraintViolation(
                constraint.Id,
                constraint.Kind,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Concurrent outage load reaches {peak} MW at {peakAt}, above the {limit} MW limit.")));
        }
    }
}
