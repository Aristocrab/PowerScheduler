namespace PowerScheduler.Application.Features.Plugins.Dtos;

public sealed class UploadPluginRequest
{
    public required string FileName { get; init; }

    public required Stream Content { get; init; }
}
