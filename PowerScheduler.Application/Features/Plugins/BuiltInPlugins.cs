using Microsoft.Extensions.DependencyInjection;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Domain.Entities;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// Turns the built-in plugins into the same <see cref="LoadedPlugin"/> entries that a DLL plugin becomes, so the registry
/// and everything that reads it treat both alike. They are registered before any DLL, so their keys are taken first.
/// </summary>
public static class BuiltInPlugins
{
    public static IReadOnlyList<LoadedPlugin> Create(IServiceProvider services)
    {
        var version = typeof(ApplicationAssemblyMarker).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

        var plugins = new List<LoadedPlugin>();
        foreach (var descriptor in BuiltInPluginCatalog.All)
        {
            // A built-in plugin is there when its components were registered (a host may register only some of them).
            var factors = descriptor.FactorKeys.Select(key => services.GetKeyedService<IScheduleFactor>(key)).OfType<IScheduleFactor>().ToList();
            var solvers = descriptor.SolverKeys.Select(key => services.GetKeyedService<IScheduleSolver>(key)).OfType<IScheduleSolver>().ToList();
            if (factors.Count == 0 && solvers.Count == 0)
            {
                continue;
            }

            plugins.Add(new LoadedPlugin
            {
                FileName = Plugin.BuiltInFilePrefix + descriptor.Key,
                Name = descriptor.Name,
                Version = version,
                IsBuiltIn = true,
                Factors = factors,
                Solvers = solvers,
                Widgets = descriptor.CreateWidgets?.Invoke(services) ?? [],
                SettingsProvider = descriptor.CreateSettings?.Invoke()
            });
        }

        return plugins;
    }
}
