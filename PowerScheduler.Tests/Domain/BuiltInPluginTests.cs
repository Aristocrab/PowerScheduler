using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class BuiltInPluginTests
{
    [Fact]
    public void CreateBuiltIn_IsEnabledLoadedAndHasNoFile()
    {
        var plugin = Plugin.CreateBuiltIn("weather", LocalizedName.Create("Погода", "Weather"), "1.0.0", ["weather"], []);

        plugin.IsBuiltIn.ShouldBeTrue();
        plugin.Enabled.ShouldBeTrue();
        plugin.Loaded.ShouldBeTrue();
        plugin.FileName.ShouldBe("built-in:weather");
        plugin.FactorKeys.ShouldBe(["weather"]);
        plugin.SolverKeys.ShouldBeEmpty();
    }

    [Fact]
    public void CreateBuiltIn_RequiresAKeyAndAName()
    {
        Should.Throw<DomainException>(() => Plugin.CreateBuiltIn(" ", LocalizedName.Create("Погода", "Weather"), "1.0.0", [], []));
        Should.Throw<DomainException>(() => Plugin.CreateBuiltIn("weather", LocalizedName.Create(" ", "Weather"), "1.0.0", [], []));
    }

    [Fact]
    public void BuiltInPlugin_CanBeSwitchedOffAndOn()
    {
        var plugin = Plugin.CreateBuiltIn("weighted-greedy", LocalizedName.Create("Зважений жадібний алгоритм", "Weighted greedy"), "1.0.0", [], ["weighted-greedy"]);

        plugin.Disable();
        plugin.Enabled.ShouldBeFalse();

        plugin.Enable();
        plugin.Enabled.ShouldBeTrue();
    }

    [Fact]
    public void ExternalPlugin_IsNotBuiltIn()
    {
        Plugin.Create("demo.dll", LocalizedName.Create("Демо", "Demo"), "1.0", [], []).IsBuiltIn.ShouldBeFalse();
    }

    [Fact]
    public void Catalog_ListsEveryBuiltInFactorAndAlgorithmOnce()
    {
        var catalog = BuiltInPluginCatalog.All;

        catalog.Select(p => p.Key).ShouldBe(
            ["weather", "public-holidays", "day-type", "night-hours", "round-robin-fairness", "weighted-greedy"],
            ignoreOrder: true);
        catalog.SelectMany(p => p.FactorKeys).ShouldBe(["weather", "public-holidays", "day-type", "night-hours"], ignoreOrder: true);
        catalog.SelectMany(p => p.SolverKeys).ShouldBe(["round-robin-fairness", "weighted-greedy"], ignoreOrder: true);
        catalog.Select(p => p.Key).ShouldAllBe(key => PluginKey.IsValid(key));
    }
}
