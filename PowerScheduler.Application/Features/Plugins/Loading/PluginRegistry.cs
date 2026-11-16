using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins.Loading;

public sealed class PluginRegistry : IPluginRegistry
{
    private readonly object _lock = new();
    private readonly HashSet<string> _factorKeys;
    private readonly HashSet<string> _solverKeys;
    private readonly HashSet<string> _widgetKeys;
    private IReadOnlyList<LoadedPlugin> _plugins = [];
    private IReadOnlyList<IScheduleFactor> _factors = [];
    private IReadOnlyList<IScheduleSolver> _solvers = [];
    private IReadOnlyList<IDashboardWidget> _widgets = [];

    /// <param name="builtInFactorKeys">Keys the built-in factors already use; a plugin cannot take them.</param>
    /// <param name="builtInSolverKeys">Keys the built-in solvers already use; a plugin cannot take them.</param>
    /// <param name="builtInWidgetKeys">Keys the built-in widgets already use; a plugin cannot take them.</param>
    public PluginRegistry(
        IEnumerable<string> builtInFactorKeys,
        IEnumerable<string> builtInSolverKeys,
        IEnumerable<string>? builtInWidgetKeys = null)
    {
        _factorKeys = [.. builtInFactorKeys];
        _solverKeys = [.. builtInSolverKeys];
        _widgetKeys = [.. builtInWidgetKeys ?? []];
    }

    public IReadOnlyList<LoadedPlugin> Plugins => Volatile.Read(ref _plugins);

    public IReadOnlyList<IScheduleFactor> Factors => Volatile.Read(ref _factors);

    public IReadOnlyList<IScheduleSolver> Solvers => Volatile.Read(ref _solvers);

    public IReadOnlyList<IDashboardWidget> Widgets => Volatile.Read(ref _widgets);

    public bool IsFactorKeyTaken(string key)
    {
        lock (_lock)
        {
            return _factorKeys.Contains(key);
        }
    }

    public bool IsSolverKeyTaken(string key)
    {
        lock (_lock)
        {
            return _solverKeys.Contains(key);
        }
    }

    public bool IsWidgetKeyTaken(string key)
    {
        lock (_lock)
        {
            return _widgetKeys.Contains(key);
        }
    }

    public LoadedPlugin Register(LoadedPlugin candidate)
    {
        lock (_lock)
        {
            var accepted = candidate.Error is not null ? candidate : Accept(candidate);

            Volatile.Write(ref _plugins, [.. _plugins, accepted]);
            Volatile.Write(ref _factors, [.. _factors, .. accepted.Factors]);
            Volatile.Write(ref _solvers, [.. _solvers, .. accepted.Solvers]);
            Volatile.Write(ref _widgets, [.. _widgets, .. accepted.Widgets]);
            return accepted;
        }
    }

    public bool Unregister(string fileName)
    {
        lock (_lock)
        {
            var removed = _plugins.FirstOrDefault(
                plugin => string.Equals(plugin.FileName, fileName, StringComparison.OrdinalIgnoreCase));
            if (removed is null)
            {
                return false;
            }

            var remaining = _plugins
                .Where(plugin => !string.Equals(plugin.FileName, fileName, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            _factorKeys.ExceptWith(removed.Factors.Select(factor => factor.Key));
            _solverKeys.ExceptWith(removed.Solvers.Select(solver => solver.Key));
            _widgetKeys.ExceptWith(removed.Widgets.Select(widget => widget.Key));
            Volatile.Write(ref _plugins, remaining);
            Volatile.Write(ref _factors, remaining.SelectMany(plugin => plugin.Factors).ToArray());
            Volatile.Write(ref _solvers, remaining.SelectMany(plugin => plugin.Solvers).ToArray());
            Volatile.Write(ref _widgets, remaining.SelectMany(plugin => plugin.Widgets).ToArray());
            removed.LoadContext?.Unload();
            return true;
        }
    }

    private LoadedPlugin Accept(LoadedPlugin candidate)
    {
        var warnings = candidate.Warnings.ToList();
        var factors = candidate.Factors.Where(factor => Claim(() => factor.Key, factor, "factor", _factorKeys, warnings)).ToList();
        var solvers = candidate.Solvers.Where(solver => Claim(() => solver.Key, solver, "solver", _solverKeys, warnings)).ToList();
        var widgets = candidate.Widgets.Where(widget => Claim(() => widget.Key, widget, "widget", _widgetKeys, warnings)).ToList();

        return new LoadedPlugin
        {
            FileName = candidate.FileName,
            Name = candidate.Name,
            Version = candidate.Version,
            Factors = factors,
            Solvers = solvers,
            Widgets = widgets,
            SettingsProvider = candidate.SettingsProvider,
            Warnings = warnings,
            LoadContext = candidate.LoadContext
        };
    }

    private static bool Claim(Func<string> readKey, object owner, string kind, HashSet<string> takenKeys, List<string> warnings)
    {
        string key;
        try
        {
            key = readKey();
        }
        catch (Exception exception)
        {
            warnings.Add($"{owner.GetType().FullName} was skipped: reading its key failed ({exception.GetBaseException().Message}).");
            return false;
        }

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
