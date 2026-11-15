namespace PowerScheduler.Application.Features.Settings.Dtos;

/// <summary>
/// Which service to ask for its models; a value left out is taken from the saved settings, so the list can
/// be loaded before the form is saved.
/// </summary>
public sealed class ListAiModelsRequest
{
    public string? AiBaseUrl { get; init; }

    public string? AiApiKey { get; init; }
}
