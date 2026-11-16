using Microsoft.Extensions.DependencyInjection;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins;

public static class PluginServiceCollectionExtensions
{
    /// <summary>
    /// Scans the folder for plugin DLLs and puts them into the plugin registry, which can still grow while the service runs.
    /// Call this after the built-in factors and solvers are registered, so that clashing keys are rejected.
    /// </summary>
    public static IServiceCollection AddPlugins(this IServiceCollection services, string folder)
    {
        return services.AddPlugins(PluginLoader.LoadFolder(folder));
    }

    public static IServiceCollection AddPlugins(this IServiceCollection services, IReadOnlyList<LoadedPlugin> candidates)
    {
        // Built on first use, because the built-in factors and solvers come from the container. They go in first, so a
        // DLL that asks for the same key is told it is taken.
        services.AddSingleton<IPluginRegistry>(provider =>
        {
            var registry = new PluginRegistry([], []);
            foreach (var builtIn in BuiltInPlugins.Create(provider))
            {
                registry.Register(builtIn);
            }

            foreach (var candidate in candidates)
            {
                registry.Register(candidate);
            }

            return registry;
        });
        return services;
    }
}
