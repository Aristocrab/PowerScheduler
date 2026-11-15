using PowerScheduler.Application.Features.Plugins.Dtos;

namespace PowerScheduler.Application.Features.PluginAuthoring.Dtos;

public sealed class AuthorPluginResult
{
    public required bool Succeeded { get; init; }

    /// <summary>
    /// What is wrong with the code, written so the author (the AI) can fix it.
    /// </summary>
    public IReadOnlyList<string> Errors { get; init; } = [];

    public PluginResponse? Plugin { get; init; }
}
