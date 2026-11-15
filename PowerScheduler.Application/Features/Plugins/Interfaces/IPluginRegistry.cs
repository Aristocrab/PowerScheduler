using PowerScheduler.Application.Features.Plugins.Loading;

namespace PowerScheduler.Application.Features.Plugins.Interfaces;

public interface IPluginRegistry
{
    IReadOnlyList<LoadedPlugin> Plugins { get; }
}
