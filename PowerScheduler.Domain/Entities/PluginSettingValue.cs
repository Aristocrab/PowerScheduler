using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

/// <summary>
/// One value an administrator set for a setting a plugin declares. Values of secret fields are stored encrypted.
/// Values stay when the plugin is switched off, so they are there again when it is switched back on.
/// </summary>
public sealed class PluginSettingValue : Entity
{
    public const int KeyMaxLength = 100;
    public const int ValueMaxLength = 4000;

    private PluginSettingValue()
    {
    }

    public Guid PluginId { get; private set; }

    public string Key { get; private set; } = string.Empty;

    /// <summary>The text of the value, or its encrypted form when <see cref="IsSecret"/> is true.</summary>
    public string Value { get; private set; } = string.Empty;

    public bool IsSecret { get; private set; }

    public static PluginSettingValue Create(Guid pluginId, string key, string value, bool isSecret)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > KeyMaxLength)
        {
            throw new DomainException("Setting key is required.");
        }

        var setting = new PluginSettingValue { PluginId = pluginId, Key = key };
        setting.Set(value, isSecret);
        return setting;
    }

    public void Set(string value, bool isSecret)
    {
        if (value is null || value.Length > ValueMaxLength)
        {
            throw new DomainException("Setting value is too long.");
        }

        Value = value;
        IsSecret = isSecret;
    }
}
