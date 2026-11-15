namespace PowerScheduler.Application.Features.Calculations.Dtos;

public sealed class SolverResponse
{
    public required string Key { get; init; }

    public required string DisplayName { get; init; }

    public required bool Enabled { get; init; }
}
