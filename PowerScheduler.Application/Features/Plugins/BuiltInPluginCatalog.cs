using PowerScheduler.Application.Features.Calculations.Solvers;
using PowerScheduler.Application.Features.Factors.BuiltIn;
using Microsoft.Extensions.DependencyInjection;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// The factors and algorithms that ship with the application. Each one is presented as its own built-in
/// plugin so that it can be switched off like any other plugin.
/// </summary>
public static class BuiltInPluginCatalog
{
    public static IReadOnlyList<BuiltInPluginDescriptor> All { get; } =
    [
        new BuiltInPluginDescriptor(
            WeatherFactor.FactorKey,
            WeatherFactor.Names,
            [WeatherFactor.FactorKey],
            [],
            () => new WeatherSettings(),
            provider => [new WeatherWidget(provider.GetRequiredService<IServiceScopeFactory>())]),
        new BuiltInPluginDescriptor(PublicHolidaysFactor.FactorKey, PublicHolidaysFactor.Names, [PublicHolidaysFactor.FactorKey], []),
        new BuiltInPluginDescriptor(DayTypeFactor.FactorKey, DayTypeFactor.Names, [DayTypeFactor.FactorKey], []),
        new BuiltInPluginDescriptor(
            NightHoursFactor.FactorKey,
            NightHoursFactor.Names,
            [NightHoursFactor.FactorKey],
            [],
            () => new NightHoursSettings()),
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
        Func<IPluginSettings>? settings = null,
        Func<IServiceProvider, IReadOnlyList<IDashboardWidget>>? widgets = null)
    {
        Key = key;
        Name = LocalizedNames.FromComponent(names, $"Built-in plugin '{key}'");
        FactorKeys = factorKeys;
        SolverKeys = solverKeys;
        CreateSettings = settings;
        CreateWidgets = widgets;
    }

    public string Key { get; }

    public LocalizedName Name { get; }

    public string[] FactorKeys { get; }

    public string[] SolverKeys { get; }

    /// <summary>Makes the settings the plugin declares, or null when it declares none.</summary>
    public Func<IPluginSettings>? CreateSettings { get; }

    /// <summary>Makes the dashboard widgets the plugin provides (they may need services), or null when it has none.</summary>
    public Func<IServiceProvider, IReadOnlyList<IDashboardWidget>>? CreateWidgets { get; }
}
