using NodaTime;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Schedules.Dtos;

public sealed class ScheduleDetailsResponse
{
    public required Guid Id { get; init; }

    public required Guid RegionId { get; init; }

    public required string Name { get; init; }

    public required Instant StartsAt { get; init; }

    public required Instant EndsAt { get; init; }

    public required ScheduleStatus Status { get; init; }

    public Instant? PublishedAt { get; init; }

    public required IReadOnlyList<ScheduleSlotResponse> Slots { get; init; }

    public required IReadOnlyList<ScheduleConstraintResponse> Constraints { get; init; }

    public required IReadOnlyList<ConstraintViolationResponse> Violations { get; init; }
}
