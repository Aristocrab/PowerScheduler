using System.Reflection;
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

    public static LoadedPlugin LoadFile(string path)
    {
        var fileName = Path.GetFileName(path);
        var fallbackName = Path.GetFileNameWithoutExtension(path);

        try
        {
            var context = new PluginLoadContext(path);
            var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(path));
            var assemblyName = assembly.GetName();
            var warnings = new List<string>();

            var factors = new List<IScheduleFactor>();
            var solvers = new List<IScheduleSolver>();

            foreach (var type in GetTypes(assembly, warnings)
                         .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }))
            {
                var isFactor = typeof(IScheduleFactor).IsAssignableFrom(type);
                var isSolver = typeof(IScheduleSolver).IsAssignableFrom(type);
                if (!isFactor && !isSolver)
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
                }
                catch (Exception ex)
                {
                    warnings.Add($"{type.FullName} was skipped: {ex.GetBaseException().Message}");
                }
            }

            return new LoadedPlugin
            {
                FileName = fileName,
                Name = assemblyName.Name ?? fallbackName,
                Version = assemblyName.Version?.ToString() ?? "unknown",
                Factors = factors,
                Solvers = solvers,
                Warnings = warnings
            };
        }
        catch (Exception ex)
        {
            return new LoadedPlugin
            {
                FileName = fileName,
                Name = fallbackName,
                Version = "unknown",
                Error = ex.GetBaseException().Message
            };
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
