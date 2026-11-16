using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

/// <summary>When "night" starts and ends, for the night-hours factor.</summary>
public sealed class NightHoursSettings : IPluginSettings
{
    public const string StartHourKey = "start-hour";
    public const string EndHourKey = "end-hour";

    public IReadOnlyList<SettingField> Fields { get; } =
    [
        new SettingField
        {
            Key = StartHourKey,
            DisplayNames = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "Початок ночі, година",
                [PluginLanguages.English] = "Night starts at hour"
            },
            Descriptions = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "Від 0 до 23. Відключення в нічні години вважаються найменш болісними.",
                [PluginLanguages.English] = "From 0 to 23. Outages at night are the least painful."
            },
            Type = SettingFieldType.Number,
            Required = true,
            Default = "22",
            Min = 0,
            Max = 23
        },
        new SettingField
        {
            Key = EndHourKey,
            DisplayNames = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "Кінець ночі, година",
                [PluginLanguages.English] = "Night ends at hour"
            },
            Descriptions = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "Від 0 до 23. Якщо менше за початок, ніч переходить через північ.",
                [PluginLanguages.English] = "From 0 to 23. If it is below the start, the night runs through midnight."
            },
            Type = SettingFieldType.Number,
            Required = true,
            Default = "6",
            Min = 0,
            Max = 23
        }
    ];
}
