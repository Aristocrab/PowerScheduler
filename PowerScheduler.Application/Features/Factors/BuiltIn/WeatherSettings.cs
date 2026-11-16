using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors.BuiltIn;

/// <summary>What temperature counts as comfortable, how fast tolerance falls away from it, and the weather widget size.</summary>
public sealed class WeatherSettings : IPluginSettings
{
    public const string ComfortKey = "comfort-temperature";
    public const string DeviationKey = "extreme-deviation";
    public const string RowsKey = "widget-rows";

    public IReadOnlyList<SettingField> Fields { get; } =
    [
        new SettingField
        {
            Key = ComfortKey,
            DisplayNames = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "Комфортна температура, °C",
                [PluginLanguages.English] = "Comfortable temperature, °C"
            },
            Descriptions = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "За цієї температури відключення переносяться найкраще; чим далі від неї (мороз чи спека), тим гірше.",
                [PluginLanguages.English] = "At this temperature outages are tolerated best; the further from it (frost or heat), the worse."
            },
            Type = SettingFieldType.Number,
            Required = true,
            Default = "20",
            Min = -10,
            Max = 35
        },
        new SettingField
        {
            Key = DeviationKey,
            DisplayNames = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "Екстремальне відхилення, °C",
                [PluginLanguages.English] = "Extreme deviation, °C"
            },
            Descriptions = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "На скільки градусів від комфортної температури відключення вже небажані найбільше (оцінка 0). Менше число робить чинник чутливішим.",
                [PluginLanguages.English] = "How many degrees from the comfortable temperature outages become the least desirable (score 0). A smaller number makes the factor more sensitive."
            },
            Type = SettingFieldType.Number,
            Required = true,
            Default = "25",
            Min = 5,
            Max = 60
        },
        new SettingField
        {
            Key = RowsKey,
            DisplayNames = new Dictionary<string, string>
            {
                [PluginLanguages.Ukrainian] = "Рядків у віджеті погоди",
                [PluginLanguages.English] = "Rows in the weather widget"
            },
            Type = SettingFieldType.Number,
            Required = true,
            Default = "5",
            Min = 1,
            Max = 10
        }
    ];
}
