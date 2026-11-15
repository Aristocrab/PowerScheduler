using Microsoft.Extensions.DependencyInjection;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins;

public static class PluginServiceCollectionExtensions
{
    /// <summary>
    /// Scans the folder for plugin DLLs and registers their factors and solvers as keyed services.
    /// Call this after the built-in factors and solvers are registered, so that clashing keys are rejected.
    /// </summary>
    public static IServiceCollection AddPlugins(this IServiceCollection services, string folder)
    {
        return services.AddPlugins(PluginLoader.LoadFolder(folder));
    }

    public static IServiceCollection AddPlugins(this IServiceCollection services, IReadOnlyList<LoadedPlugin> candidates)
    {
        var factorKeys = RegisteredKeys<IScheduleFactor>(services);
        var solverKeys = RegisteredKeys<IScheduleSolver>(services);
        var accepted = new List<LoadedPlugin>();

        foreach (var plugin in candidates)
        {
            if (plugin.Error is not null)
            {
                accepted.Add(plugin);
                continue;
            }

            var warnings = plugin.Warnings.ToList();
            var factors = new List<IScheduleFactor>();
            var solvers = new List<IScheduleSolver>();

            foreach (var factor in plugin.Factors)
            {
                var key = ReadKey(() => factor.Key, factor, warnings);
                if (key is null || !Claim(key, "factor", factorKeys, warnings))
                {
                    continue;
                }

                services.AddSingleton(factor);
                services.AddKeyedSingleton(key, factor);
                factors.Add(factor);
            }

            foreach (var solver in plugin.Solvers)
            {
                var key = ReadKey(() => solver.Key, solver, warnings);
                if (key is null || !Claim(key, "solver", solverKeys, warnings))
                {
                    continue;
                }

                services.AddSingleton(solver);
                services.AddKeyedSingleton(key, solver);
                solvers.Add(solver);
            }

            accepted.Add(new LoadedPlugin
            {
                FileName = plugin.FileName,
                Name = plugin.Name,
                Version = plugin.Version,
                Factors = factors,
                Solvers = solvers,
                Warnings = warnings
            });
        }

        services.AddSingleton<IPluginRegistry>(new PluginRegistry(accepted));
        return services;
    }

    private static HashSet<string> RegisteredKeys<TService>(IServiceCollection services) =>
        services
            .Where(d => d.IsKeyedService && d.ServiceType == typeof(TService))
            .Select(d => d.ServiceKey)
            .OfType<string>()
            .ToHashSet();

    private static string? ReadKey(Func<string> read, object owner, List<string> warnings)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            warnings.Add($"{owner.GetType().FullName} was skipped: reading its key failed ({ex.GetBaseException().Message}).");
            return null;
        }
    }

    private static bool Claim(string key, string kind, HashSet<string> takenKeys, List<string> warnings)
    {
        if (!PluginKey.IsValid(key))
        {
            warnings.Add($"The {kind} key '{key}' was skipped: keys must be lowercase kebab-case.");
            return false;
        }

        if (!takenKeys.Add(key))
        {
            warnings.Add($"The {kind} key '{key}' was skipped: it is already registered.");
            return false;
        }

        return true;
    }
}
