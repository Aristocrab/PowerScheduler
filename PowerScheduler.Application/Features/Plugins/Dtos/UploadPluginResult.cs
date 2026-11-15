namespace PowerScheduler.Application.Features.Plugins.Dtos;

public sealed class UploadPluginResult
{
    public required UploadPluginOutcome Outcome { get; init; }

    public PluginResponse? Plugin { get; init; }

    public string? Error { get; init; }
}
