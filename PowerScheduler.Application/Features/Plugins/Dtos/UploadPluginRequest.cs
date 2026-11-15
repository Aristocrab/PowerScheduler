namespace PowerScheduler.Application.Features.Plugins.Dtos;

public sealed class UploadPluginRequest
{
    public required string FileName { get; init; }

    /// <summary>
    /// Whether a plugin that is new to the system starts switched on; plugins written by the AI start off.
    /// </summary>
    public bool Enabled { get; init; } = true;

    public required Stream Content { get; init; }
}
