using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins.Interfaces;

/// <summary>
/// Every plugin that is loaded right now. It can grow while the service runs, so a plugin added at runtime
/// needs no restart.
/// </summary>
public interface IPluginRegistry
{
    IReadOnlyList<LoadedPlugin> Plugins { get; }

    /// <summary>
    /// The factors of all loaded plugins (the built-in ones are not in the registry).
    /// </summary>
    IReadOnlyList<IScheduleFactor> Factors { get; }

    /// <summary>
    /// The solvers of all loaded plugins (the built-in ones are not in the registry).
    /// </summary>
    IReadOnlyList<IScheduleSolver> Solvers { get; }

    /// <summary>
    /// The dashboard widgets of all loaded plugins.
    /// </summary>
    IReadOnlyList<IDashboardWidget> Widgets { get; }

    /// <summary>
    /// Adds a plugin. Components with an invalid or already used key are left out and reported as warnings
    /// of the returned plugin, which holds only what was accepted.
    /// </summary>
    LoadedPlugin Register(LoadedPlugin candidate);

    bool IsFactorKeyTaken(string key);

    bool IsSolverKeyTaken(string key);

    bool IsWidgetKeyTaken(string key);

    bool Unregister(string fileName);
}
