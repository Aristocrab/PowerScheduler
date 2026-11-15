using PowerScheduler.Application.Common;

namespace PowerScheduler.Application.Features.Plugins.Dtos;

/// <summary>
/// A short reference to the plugin that provides a factor or an algorithm.
/// </summary>
public sealed class PluginRefResponse
{
    public required Guid Id { get; init; }

    public required LocalizedNameResponse Name { get; init; }

    public required bool IsBuiltIn { get; init; }

    public required bool Enabled { get; init; }
}
