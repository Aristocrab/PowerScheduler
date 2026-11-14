namespace PowerScheduler.Domain.Enums;

public enum ScheduleConstraintKind
{
    MaxOutageDuration = 0,
    MinGapBetweenOutages = 1,
    MaxConcurrentLoad = 2
}
