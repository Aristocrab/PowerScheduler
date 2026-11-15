using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Plugins.Dtos;

namespace PowerScheduler.Application.Features.Algorithms.Dtos;

public sealed class AlgorithmResponse
{
    public required string Key { get; init; }

    public required LocalizedNameResponse Name { get; init; }

    /// <summary>
    /// The plugin that provides the algorithm; null only if it is not tracked as a plugin.
    /// </summary>
    public PluginRefResponse? Plugin { get; init; }

    /// <summary>
    /// False when the plugin that provides the algorithm is switched off.
    /// </summary>
    public required bool Available { get; init; }

    /// <summary>
    /// True for the one algorithm that builds the schedules.
    /// </summary>
    public required bool IsActive { get; init; }
}
