using NodaTime;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Dtos;

public sealed class ScheduleConstraintResponse
{
    public required Guid Id { get; init; }

    public required ScheduleConstraintKind Kind { get; init; }

    public Guid? QueueId { get; init; }

    public Guid? GridSectorId { get; init; }

    public Duration? DurationLimit { get; init; }

    public decimal? LoadLimitMw { get; init; }
}
