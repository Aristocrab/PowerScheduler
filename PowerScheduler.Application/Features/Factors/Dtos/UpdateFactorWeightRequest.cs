namespace PowerScheduler.Application.Features.Factors.Dtos;

public sealed class UpdateFactorWeightRequest
{
    public required double Weight { get; init; }

    public required bool Enabled { get; init; }
}
