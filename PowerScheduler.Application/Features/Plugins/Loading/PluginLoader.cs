using System.Reflection;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins.Loading;

public static class PluginLoader
{
    /// <summary>
    /// Loads every *.dll in the folder into its own load context and instantiates the factors and solvers it defines.
    /// A plugin that cannot be loaded is reported through <see cref="LoadedPlugin.Error"/> instead of throwing.
    /// </summary>
    public static IReadOnlyList<LoadedPlugin> LoadFolder(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return Directory.EnumerateFiles(folder, "*.dll", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(LoadFile)
            .ToList();
    }

    public static LoadedPlugin LoadFile(string path) => Load(path, inspectOnly: false);

    /// <summary>
    /// Loads the file only to read what it provides. The assembly is read from a stream, so the file is not
    /// locked, and its load context is collectible, so the assembly is released once the result is dropped.
    /// </summary>
    public static LoadedPlugin Inspect(string path) => Load(path, inspectOnly: true);

    private static LoadedPlugin Load(string path, bool inspectOnly)
    {
        var fileName = Path.GetFileName(path);
        var fallbackName = Path.GetFileNameWithoutExtension(path);
        PluginLoadContext? loadContext = null;

        try
        {
            loadContext = new PluginLoadContext(path, isCollectible: true);

            Assembly assembly;
            if (inspectOnly)
            {
                using var stream = File.OpenRead(path);
                assembly = loadContext.LoadFromStream(stream);
            }
            else
            {
                assembly = loadContext.LoadFromAssemblyPath(Path.GetFullPath(path));
            }

            var assemblyName = assembly.GetName();
            var pluginName = LocalizedNames.FromAttribute(assembly.GetCustomAttribute<PluginDisplayNameAttribute>());
            var warnings = new List<string>();

            var factors = new List<IScheduleFactor>();
            var solvers = new List<IScheduleSolver>();
            var widgets = new List<IDashboardWidget>();
            var settingsProviders = new List<IPluginSettings>();

            foreach (var type in GetTypes(assembly, warnings)
                         .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }))
            {
                var isFactor = typeof(IScheduleFactor).IsAssignableFrom(type);
                var isSolver = typeof(IScheduleSolver).IsAssignableFrom(type);
                var isWidget = typeof(IDashboardWidget).IsAssignableFrom(type);
                var isSettings = typeof(IPluginSettings).IsAssignableFrom(type);
                if (!isFactor && !isSolver && !isWidget && !isSettings)
                {
                    continue;
                }

                if (type.GetConstructor(Type.EmptyTypes) is null)
                {
                    warnings.Add($"{type.FullName} was skipped: it has no public parameterless constructor.");
                    continue;
                }

                try
                {
                    var instance = Activator.CreateInstance(type);
                    if (instance is IScheduleFactor factor)
                    {
                        factors.Add(factor);
                    }

                    if (instance is IScheduleSolver solver)
                    {
                        solvers.Add(solver);
                    }

                    if (instance is IDashboardWidget widget)
                    {
                        widgets.Add(widget);
                    }

                    if (instance is IPluginSettings declaredSettings)
                    {
                        settingsProviders.Add(declaredSettings);
                    }
                }
                catch (Exception ex)
                {
                    warnings.Add($"{type.FullName} was skipped: {ex.GetBaseException().Message}");
                }
            }

            // Every name must exist in every supported language, or the plugin is rejected as a whole.
            foreach (var factor in factors)
            {
                LocalizedNames.FromComponent(factor.DisplayNames, $"Factor '{factor.Key}'");
            }

            foreach (var solver in solvers)
            {
                LocalizedNames.FromComponent(solver.DisplayNames, $"Solver '{solver.Key}'");
            }

            foreach (var widget in widgets)
            {
                LocalizedNames.FromComponent(widget.DisplayNames, $"Widget '{widget.Key}'");
            }

            // Two settings classes would be ambiguous, so the plugin simply gets none (and a warning says why).
            IPluginSettings? settingsProvider = null;
            if (settingsProviders.Count > 1)
            {
                warnings.Add("The plugin declares settings in more than one class, so none of them are used: keep one class that implements IPluginSettings.");
            }
            else if (settingsProviders.Count == 1)
            {
                try
                {
                    PluginSettingsRules.Validate(settingsProviders[0]);
                    settingsProvider = settingsProviders[0];
                }
                catch (InvalidOperationException exception)
                {
                    warnings.Add($"The plugin settings were skipped: {exception.Message}");
                }
            }

            return new LoadedPlugin
            {
                FileName = fileName,
                Name = pluginName,
                Version = assemblyName.Version?.ToString() ?? "unknown",
                Factors = factors,
                Solvers = solvers,
                Widgets = widgets,
                SettingsProvider = settingsProvider,
                Warnings = warnings,
                LoadContext = inspectOnly ? null : loadContext
            };
        }
        catch (Exception ex)
        {
            if (!inspectOnly)
            {
                loadContext?.Unload();
            }

            return new LoadedPlugin
            {
                FileName = fileName,
                Name = LocalizedName.Create(fallbackName, fallbackName),
                Version = "unknown",
                Error = ex.GetBaseException().Message
            };
        }
        finally
        {
            if (inspectOnly)
            {
                loadContext?.Unload();
            }
        }
    }

    private static IEnumerable<Type> GetTypes(Assembly assembly, List<string> warnings)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            warnings.Add($"Some types could not be loaded: {ex.LoaderExceptions.FirstOrDefault()?.Message}");
            return ex.Types.OfType<Type>();
        }
    }
}
