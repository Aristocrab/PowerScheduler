using PowerScheduler.Application.Common;

namespace PowerScheduler.Application.Features.Plugins.Dtos;

/// <summary>The settings one plugin declares, with their current values: one section on the Settings page.</summary>
public sealed class PluginSettingsSectionResponse
{
    public required Guid PluginId { get; init; }

    public required LocalizedNameResponse PluginName { get; init; }

    public required IReadOnlyList<PluginSettingFieldResponse> Fields { get; init; }
}

public sealed class PluginSettingFieldResponse
{
    public required string Key { get; init; }

    public required LocalizedNameResponse Label { get; init; }

    public LocalizedNameResponse? Description { get; init; }

    /// <summary>"text", "number", "toggle", "select" or "secret".</summary>
    public required string Type { get; init; }

    public required bool Required { get; init; }

    public double? Min { get; init; }

    public double? Max { get; init; }

    public string? Default { get; init; }

    public required IReadOnlyList<PluginSettingOptionResponse> Options { get; init; }

    /// <summary>The value an administrator set; null when none was set, and always null for secrets.</summary>
    public string? Value { get; init; }

    /// <summary>Whether a value is stored. For a secret this is all the browser ever learns.</summary>
    public required bool HasValue { get; init; }
}

public sealed class PluginSettingOptionResponse
{
    public required string Value { get; init; }

    public required LocalizedNameResponse Label { get; init; }
}

/// <summary>
/// Values by setting key. An empty value clears a setting (the default applies again). For a secret, a
/// missing or null value leaves it as it is, and an empty one removes it.
/// </summary>
public sealed class UpdatePluginSettingsRequest
{
    public required Dictionary<string, string?> Values { get; init; }
}
