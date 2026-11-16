using System.Globalization;

namespace PowerScheduler.PluginContract;

/// <summary>
/// The values an administrator set for a plugin on the Settings page. Everything is stored as text; the typed
/// getters read it back. A value that was never set (and has no default) is <c>null</c>.
/// </summary>
public sealed class PluginSettings
{
    public static PluginSettings Empty { get; } = new(new Dictionary<string, string>());

    private readonly IReadOnlyDictionary<string, string> _values;

    public PluginSettings(IReadOnlyDictionary<string, string> values)
    {
        _values = values;
    }

    public string? GetString(string key) => _values.TryGetValue(key, out var value) ? value : null;

    public double? GetNumber(string key) =>
        double.TryParse(GetString(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

    public bool? GetBool(string key) => bool.TryParse(GetString(key), out var flag) ? flag : null;
}
