namespace PowerScheduler.Application.Features.Regions.Dtos;

public sealed class UpdateRegionRequest
{
    public required string Name { get; init; }

    public required string Code { get; init; }
}
