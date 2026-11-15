using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins.Loading;

public sealed class LoadedPlugin
{
    public required string FileName { get; init; }

    public required LocalizedName Name { get; init; }

    public required string Version { get; init; }

    public IReadOnlyList<IScheduleFactor> Factors { get; init; } = [];

    public IReadOnlyList<IScheduleSolver> Solvers { get; init; } = [];

    public string? Error { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];

    internal PluginLoadContext? LoadContext { get; init; }
}
