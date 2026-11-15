using System.Reflection;
using System.Runtime.Loader;

namespace PowerScheduler.Application.Features.Plugins.Loading;

/// <summary>
/// Isolates one plugin DLL and its dependencies. The plugin contract, NodaTime and the logging abstractions always come from the host,
/// so that plugin types implement the very same interfaces the host uses.
/// </summary>
public sealed class PluginLoadContext : AssemblyLoadContext
{
    private static readonly HashSet<string> SharedAssemblies = new(StringComparer.OrdinalIgnoreCase)
    {
        "PowerScheduler.PluginContract",
        "NodaTime",
        "Microsoft.Extensions.Logging.Abstractions"
    };

    private readonly AssemblyDependencyResolver _resolver;

    public PluginLoadContext(string pluginPath, bool isCollectible = false)
        : base(Path.GetFileNameWithoutExtension(pluginPath), isCollectible)
    {
        _resolver = new AssemblyDependencyResolver(pluginPath);
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (assemblyName.Name is not null && SharedAssemblies.Contains(assemblyName.Name))
        {
            return Default.LoadFromAssemblyName(assemblyName);
        }

        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        return path is null ? null : LoadFromAssemblyPath(path);
    }

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is null ? IntPtr.Zero : LoadUnmanagedDllFromPath(path);
    }
}
