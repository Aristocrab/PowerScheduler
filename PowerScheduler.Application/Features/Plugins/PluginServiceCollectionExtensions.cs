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
        var registry = new PluginRegistry(
            RegisteredKeys<IScheduleFactor>(services),
            RegisteredKeys<IScheduleSolver>(services),
            BuiltInPluginCatalog.All.SelectMany(descriptor => descriptor.WidgetKeys));
        foreach (var candidate in candidates)
        {
            registry.Register(candidate);
        }

        services.AddSingleton<IPluginRegistry>(registry);
        return services;
    }

    private static HashSet<string> RegisteredKeys<TService>(IServiceCollection services) =>
        services
            .Where(d => d.IsKeyedService && d.ServiceType == typeof(TService))
            .Select(d => d.ServiceKey)
            .OfType<string>()
            .ToHashSet();
}
