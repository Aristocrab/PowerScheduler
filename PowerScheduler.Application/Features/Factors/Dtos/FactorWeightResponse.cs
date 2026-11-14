using NodaTime;

namespace PowerScheduler.Application.Features.Factors.Dtos;

public sealed class FactorWeightResponse
{
    public required double Value { get; init; }

    public required bool Enabled { get; init; }

    public required Instant UpdatedAt { get; init; }
}
