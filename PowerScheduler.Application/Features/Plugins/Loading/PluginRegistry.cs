using PowerScheduler.Application.Features.Plugins.Interfaces;

namespace PowerScheduler.Application.Features.Plugins.Loading;

public sealed class PluginRegistry : IPluginRegistry
{
    public PluginRegistry(IReadOnlyList<LoadedPlugin> plugins)
    {
        Plugins = plugins;
    }

    public IReadOnlyList<LoadedPlugin> Plugins { get; }
}
