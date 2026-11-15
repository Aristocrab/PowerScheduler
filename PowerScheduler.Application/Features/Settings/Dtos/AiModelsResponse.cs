namespace PowerScheduler.Application.Features.Settings.Dtos;

public sealed class AiModelsResponse
{
    public required IReadOnlyList<string> Models { get; init; }
}
