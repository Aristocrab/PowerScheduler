using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Plugins.Dtos;

namespace PowerScheduler.Application.Features.Factors.Dtos;

public sealed class FactorResponse
{
    public required Guid Id { get; init; }

    public required string Key { get; init; }

    public required LocalizedNameResponse Name { get; init; }

    public required FactorWeightResponse Weight { get; init; }

    /// <summary>
    /// The plugin that provides the factor; set after mapping.
    /// </summary>
    public PluginRefResponse? Plugin { get; set; }
}
