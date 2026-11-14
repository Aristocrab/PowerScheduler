using NodaTime;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Dtos;

public sealed class AddScheduleConstraintRequest
{
    public required ScheduleConstraintKind Kind { get; init; }

    public Guid? QueueId { get; init; }

    public Guid? GridSectorId { get; init; }

    public Duration? DurationLimit { get; init; }

    public decimal? LoadLimitMw { get; init; }
}
