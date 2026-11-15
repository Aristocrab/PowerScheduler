using PowerScheduler.Application.Features.Calculations.Solvers;
using PowerScheduler.Application.Features.Factors.BuiltIn;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// The factors and algorithms that ship with the application. Each one is presented as its own built-in
/// plugin so that it can be switched off like any other plugin.
/// </summary>
public static class BuiltInPluginCatalog
{
    public static IReadOnlyList<BuiltInPluginDescriptor> All { get; } =
    [
        new BuiltInPluginDescriptor(WeatherFactor.FactorKey, "Weather", [WeatherFactor.FactorKey], []),
        new BuiltInPluginDescriptor(PublicHolidaysFactor.FactorKey, "Public holidays", [PublicHolidaysFactor.FactorKey], []),
        new BuiltInPluginDescriptor(DayTypeFactor.FactorKey, "Day type", [DayTypeFactor.FactorKey], []),
        new BuiltInPluginDescriptor(NightHoursFactor.FactorKey, "Night hours", [NightHoursFactor.FactorKey], []),
        new BuiltInPluginDescriptor(
            RoundRobinFairnessSolver.SolverKey,
            "Round-robin fairness",
            [],
            [RoundRobinFairnessSolver.SolverKey]),
        new BuiltInPluginDescriptor(
            WeightedGreedySolver.SolverKey,
            "Weighted greedy",
            [],
            [WeightedGreedySolver.SolverKey])
    ];
}

public sealed class BuiltInPluginDescriptor
{
    public BuiltInPluginDescriptor(string key, string name, string[] factorKeys, string[] solverKeys)
    {
        Key = key;
        Name = name;
        FactorKeys = factorKeys;
        SolverKeys = solverKeys;
    }

    public string Key { get; }

    public string Name { get; }

    public string[] FactorKeys { get; }

    public string[] SolverKeys { get; }
}
