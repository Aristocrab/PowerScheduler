namespace PowerScheduler.Application.Features.Factors.Dtos;

public sealed class FactorResponse
{
    public required Guid Id { get; init; }

    public required string Key { get; init; }

    public required string DisplayName { get; init; }

    public required FactorWeightResponse Weight { get; init; }
}
