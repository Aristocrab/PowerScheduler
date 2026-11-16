namespace PowerScheduler.PluginContract;

/// <summary>
/// Lets a plugin declare settings. The host draws the form on the Settings page (one section per plugin),
/// checks and stores the values, and hands them back through <see cref="PluginSettings"/> in the contexts of the
/// plugin's factors, solvers and widgets. A plugin may contain at most one class that implements this.
/// </summary>
public interface IPluginSettings
{
    IReadOnlyList<SettingField> Fields { get; }
}

public enum SettingFieldType
{
    Text,
    Number,
    Toggle,
    Select,

    /// <summary>
    /// Stored encrypted and never sent back to the browser (an API key, for example).
    /// </summary>
    Secret
}

public sealed class SettingField
{
    /// <summary>Lowercase kebab-case, unique inside the plugin.</summary>
    public required string Key { get; init; }

    /// <summary>The label in every language of <see cref="PluginLanguages"/>.</summary>
    public required IReadOnlyDictionary<string, string> DisplayNames { get; init; }

    /// <summary>An optional hint under the field, in every language of <see cref="PluginLanguages"/>.</summary>
    public IReadOnlyDictionary<string, string>? Descriptions { get; init; }

    public required SettingFieldType Type { get; init; }

    public bool Required { get; init; }

    /// <summary>The value used until an administrator sets one. Numbers use '.', toggles "true" or "false".</summary>
    public string? Default { get; init; }

    /// <summary>For numbers only.</summary>
    public double? Min { get; init; }

    /// <summary>For numbers only.</summary>
    public double? Max { get; init; }

    /// <summary>For <see cref="SettingFieldType.Select"/> only.</summary>
    public IReadOnlyList<SettingOption> Options { get; init; } = [];
}

public sealed class SettingOption
{
    public required string Value { get; init; }

    public required IReadOnlyDictionary<string, string> DisplayNames { get; init; }
}
