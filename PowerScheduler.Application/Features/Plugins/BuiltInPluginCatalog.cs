using PowerScheduler.Application.Features.Calculations.Solvers;
using PowerScheduler.Application.Features.Factors.BuiltIn;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// The factors and algorithms that ship with the application. Each one is presented as its own built-in
/// plugin so that it can be switched off like any other plugin.
/// </summary>
public static class BuiltInPluginCatalog
{
    public static IReadOnlyList<BuiltInPluginDescriptor> All { get; } =
    [
        new BuiltInPluginDescriptor(WeatherFactor.FactorKey, WeatherFactor.Names, [WeatherFactor.FactorKey], [], [WeatherWidget.WidgetKey]),
        new BuiltInPluginDescriptor(PublicHolidaysFactor.FactorKey, PublicHolidaysFactor.Names, [PublicHolidaysFactor.FactorKey], []),
        new BuiltInPluginDescriptor(DayTypeFactor.FactorKey, DayTypeFactor.Names, [DayTypeFactor.FactorKey], []),
        new BuiltInPluginDescriptor(NightHoursFactor.FactorKey, NightHoursFactor.Names, [NightHoursFactor.FactorKey], []),
        new BuiltInPluginDescriptor(
            RoundRobinFairnessSolver.SolverKey,
            RoundRobinFairnessSolver.Names,
            [],
            [RoundRobinFairnessSolver.SolverKey]),
        new BuiltInPluginDescriptor(
            WeightedGreedySolver.SolverKey,
            WeightedGreedySolver.Names,
            [],
            [WeightedGreedySolver.SolverKey])
    ];
}

public sealed class BuiltInPluginDescriptor
{
    public BuiltInPluginDescriptor(
        string key,
        IReadOnlyDictionary<string, string> names,
        string[] factorKeys,
        string[] solverKeys,
        string[]? widgetKeys = null)
    {
        Key = key;
        Name = LocalizedNames.FromComponent(names, $"Built-in plugin '{key}'");
        FactorKeys = factorKeys;
        SolverKeys = solverKeys;
        WidgetKeys = widgetKeys ?? [];
    }

    public string Key { get; }

    public LocalizedName Name { get; }

    public string[] FactorKeys { get; }

    public string[] SolverKeys { get; }

    /// <summary>The dashboard widgets the plugin provides; a plugin cannot take these keys.</summary>
    public string[] WidgetKeys { get; }
}
