using NodaTime;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Domain.Entities;

public sealed class ScheduleConstraint : Entity
{
    private ScheduleConstraint()
    {
    }

    public Guid ScheduleId { get; private set; }

    public ScheduleConstraintKind Kind { get; private set; }

    public Guid? QueueId { get; private set; }

    public Guid? GridSectorId { get; private set; }

    public Duration? DurationLimit { get; private set; }

    public decimal? LoadLimitMw { get; private set; }

    internal static ScheduleConstraint Create(
        Guid scheduleId,
        ScheduleConstraintKind kind,
        Guid? queueId,
        Guid? gridSectorId,
        Duration? durationLimit,
        decimal? loadLimitMw)
    {
        switch (kind)
        {
            case ScheduleConstraintKind.MaxOutageDuration:
            case ScheduleConstraintKind.MinGapBetweenOutages:
                if (durationLimit is null || durationLimit <= Duration.Zero)
                {
                    throw new DomainException("A positive duration limit is required.");
                }

                if (loadLimitMw is not null || gridSectorId is not null)
                {
                    throw new DomainException("Duration constraints cannot have a load limit or grid sector.");
                }

                break;
            case ScheduleConstraintKind.MaxConcurrentLoad:
                if (loadLimitMw is null || loadLimitMw <= 0)
                {
                    throw new DomainException("A positive load limit is required.");
                }

                if (durationLimit is not null || queueId is not null)
                {
                    throw new DomainException("Load constraints cannot have a duration limit or queue.");
                }

                break;
            default:
                throw new DomainException("Constraint kind is invalid.");
        }

        return new ScheduleConstraint
        {
            ScheduleId = scheduleId,
            Kind = kind,
            QueueId = queueId,
            GridSectorId = gridSectorId,
            DurationLimit = durationLimit,
            LoadLimitMw = loadLimitMw
        };
    }
}
