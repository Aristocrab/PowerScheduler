using System.Globalization;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// The rules for plugin settings: what a plugin may declare, and whether a value an administrator typed is
/// acceptable for a declared field. The plugin only describes the rules; the host applies them.
/// </summary>
public static class PluginSettingsRules
{
    public const int MaxFields = 30;
    public const int MaxTextLength = 500;
    public const int MaxSecretLength = 2000;

    /// <summary>Throws with a message that names the offender when the declaration is not usable.</summary>
    public static void Validate(IPluginSettings provider)
    {
        var fields = provider.Fields ?? throw new InvalidOperationException("The plugin settings declare no field list.");
        if (fields.Count > MaxFields)
        {
            throw new InvalidOperationException($"A plugin can declare at most {MaxFields} settings.");
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            if (!PluginKey.IsValid(field.Key))
            {
                throw new InvalidOperationException($"Setting key '{field.Key}' must be lowercase kebab-case.");
            }

            if (!keys.Add(field.Key))
            {
                throw new InvalidOperationException($"Setting key '{field.Key}' is declared twice.");
            }

            LocalizedNames.FromComponent(field.DisplayNames, $"Setting '{field.Key}'");
            if (field.Descriptions is not null)
            {
                LocalizedNames.FromComponent(field.Descriptions, $"Setting '{field.Key}' description");
            }

            if (field.Type == SettingFieldType.Select)
            {
                if (field.Options.Count == 0)
                {
                    throw new InvalidOperationException($"Setting '{field.Key}' is a selection without options.");
                }

                foreach (var option in field.Options)
                {
                    LocalizedNames.FromComponent(option.DisplayNames, $"Option '{option.Value}' of setting '{field.Key}'");
                }
            }

            if (field.Type == SettingFieldType.Number && field.Min is { } min && field.Max is { } max && min > max)
            {
                throw new InvalidOperationException($"Setting '{field.Key}' has a minimum above its maximum.");
            }

            if (field.Type == SettingFieldType.Secret && field.Default is not null)
            {
                throw new InvalidOperationException($"Setting '{field.Key}' is a secret and cannot have a default.");
            }

            if (field.Default is not null && CheckValue(field, field.Default) is { } problem)
            {
                throw new InvalidOperationException($"The default of setting '{field.Key}' is not valid: {problem}");
            }
        }
    }

    /// <summary>Returns null when the value fits the field, otherwise a short English reason.</summary>
    public static string? CheckValue(SettingField field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return field.Required ? "A value is required." : null;
        }

        switch (field.Type)
        {
            case SettingFieldType.Text:
                return value.Length > MaxTextLength ? $"At most {MaxTextLength} characters." : null;

            case SettingFieldType.Secret:
                return value.Length > MaxSecretLength ? $"At most {MaxSecretLength} characters." : null;

            case SettingFieldType.Number:
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ||
                    !double.IsFinite(number))
                {
                    return "Not a number.";
                }

                if (field.Min is { } min && number < min)
                {
                    return $"At least {min.ToString(CultureInfo.InvariantCulture)}.";
                }

                return field.Max is { } max && number > max ? $"At most {max.ToString(CultureInfo.InvariantCulture)}." : null;

            case SettingFieldType.Toggle:
                return bool.TryParse(value, out _) ? null : "Must be true or false.";

            case SettingFieldType.Select:
                return field.Options.Any(option => string.Equals(option.Value, value, StringComparison.Ordinal))
                    ? null
                    : "Not one of the options.";

            default:
                return "Unknown field type.";
        }
    }
}
