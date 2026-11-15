using NodaTime;

namespace PowerScheduler.Application.Features.Calculations.Dtos;

public sealed class CreateCalculationRequest
{
    public required Guid ScheduleId { get; init; }

    public required string SolverKey { get; init; }

    public Duration SlotLength { get; init; } = Duration.FromHours(1);

    public int OutageSlotsPerQueue { get; init; } = 1;

    public int MaxConcurrentQueues { get; init; } = 1;
}
