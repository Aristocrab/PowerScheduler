using NodaTime;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Calculations.Dtos;

public sealed class CalculationResponse
{
    public required Guid Id { get; init; }

    public required Guid ScheduleId { get; init; }

    public required string SolverKey { get; init; }

    public required Duration SlotLength { get; init; }

    public required int OutageSlotsPerQueue { get; init; }

    public required int MaxConcurrentQueues { get; init; }

    public required CalculationStatus Status { get; init; }

    public required int ResultSlotCount { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }

    public string? Error { get; init; }

    public required Instant CreatedAt { get; init; }

    public Instant? StartedAt { get; init; }

    public Instant? FinishedAt { get; init; }
}
