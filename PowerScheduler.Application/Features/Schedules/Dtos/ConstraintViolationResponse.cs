using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Dtos;

public sealed class ConstraintViolationResponse
{
    public required Guid ConstraintId { get; init; }

    public required ScheduleConstraintKind Kind { get; init; }

    public required string Message { get; init; }
}
