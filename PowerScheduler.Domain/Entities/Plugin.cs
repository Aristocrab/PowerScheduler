using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

public sealed class Plugin : Entity
{
    public const int FileNameMaxLength = 260;
    public const int NameMaxLength = 200;
    public const int VersionMaxLength = 50;
    public const int ErrorMaxLength = 2000;

    private Plugin()
    {
    }

    public string FileName { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Version { get; private set; } = string.Empty;

    public bool Enabled { get; private set; }

    /// <summary>
    /// A plugin that ships with the application: it has no DLL and cannot be removed, only switched off.
    /// </summary>
    public bool IsBuiltIn { get; private set; }

    public bool Loaded { get; private set; }

    public string? LoadError { get; private set; }

    public string[] FactorKeys { get; private set; } = [];

    public string[] SolverKeys { get; private set; } = [];

    public const string BuiltInFilePrefix = "built-in:";

    public static Plugin CreateBuiltIn(
        string key,
        string name,
        string version,
        IEnumerable<string> factorKeys,
        IEnumerable<string> solverKeys)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new DomainException("Built-in plugin key is required.");
        }

        var plugin = new Plugin { FileName = BuiltInFilePrefix + key.Trim(), Enabled = true, IsBuiltIn = true };
        plugin.Refresh(name, version, factorKeys, solverKeys);
        return plugin;
    }

    public static Plugin Create(
        string fileName,
        string name,
        string version,
        IEnumerable<string> factorKeys,
        IEnumerable<string> solverKeys)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > FileNameMaxLength)
        {
            throw new DomainException("Plugin file name is required.");
        }

        var plugin = new Plugin { FileName = fileName.Trim(), Enabled = true };
        plugin.Refresh(name, version, factorKeys, solverKeys);
        return plugin;
    }

    public void Refresh(string name, string version, IEnumerable<string> factorKeys, IEnumerable<string> solverKeys)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Plugin name is required.");
        }

        Name = Truncate(name.Trim(), NameMaxLength);
        Version = Truncate(string.IsNullOrWhiteSpace(version) ? "unknown" : version.Trim(), VersionMaxLength);
        FactorKeys = Normalize(factorKeys);
        SolverKeys = Normalize(solverKeys);
        Loaded = true;
        LoadError = null;
    }

    public void MarkFailed(string error)
    {
        Loaded = false;
        LoadError = Truncate(string.IsNullOrWhiteSpace(error) ? "Plugin failed to load." : error.Trim(), ErrorMaxLength);
    }

    /// <summary>
    /// The file is stored and was inspected, but plugins are registered once at startup,
    /// so it is not active until the service restarts.
    /// </summary>
    public void MarkAwaitingRestart()
    {
        Loaded = false;
        LoadError = null;
    }

    public void MarkMissing()
    {
        MarkFailed("Plugin file was not found in the plugins folder.");
    }

    public void Enable()
    {
        Enabled = true;
    }

    public void Disable()
    {
        Enabled = false;
    }

    private static string[] Normalize(IEnumerable<string> keys) =>
        keys.Where(k => !string.IsNullOrWhiteSpace(k)).Distinct().Order().ToArray();

    private static string Truncate(string value, int maxLength) =>
        value.Length > maxLength ? value[..maxLength] : value;
}
