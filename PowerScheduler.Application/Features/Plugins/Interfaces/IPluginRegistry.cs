using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins.Interfaces;

/// <summary>
/// Every plugin that is loaded right now: the built-in ones (marked <c>IsBuiltIn</c>, no DLL) and those loaded from DLLs. It can grow while the service runs, so a plugin added at runtime
/// needs no restart.
/// </summary>
public interface IPluginRegistry
{
    IReadOnlyList<LoadedPlugin> Plugins { get; }

    /// <summary>
    /// The factors of all plugins, built-in and DLL alike.
    /// </summary>
    IReadOnlyList<IScheduleFactor> Factors { get; }

    /// <summary>
    /// The solvers of all plugins, built-in and DLL alike.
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
