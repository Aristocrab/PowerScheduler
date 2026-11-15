using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class PluginTests
{
    private static readonly LocalizedName Acme = LocalizedName.Create("Акме", "Acme");

    [Fact]
    public void Create_StartsEnabledAndLoaded()
    {
        var plugin = Plugin.Create("acme.dll", Acme, "1.2.3.0", ["b-factor", "a-factor"], ["a-solver"]);

        plugin.FileName.ShouldBe("acme.dll");
        plugin.Name.ShouldBe(Acme);
        plugin.Version.ShouldBe("1.2.3.0");
        plugin.Enabled.ShouldBeTrue();
        plugin.Loaded.ShouldBeTrue();
        plugin.LoadError.ShouldBeNull();
        plugin.FactorKeys.ShouldBe(["a-factor", "b-factor"]);
        plugin.SolverKeys.ShouldBe(["a-solver"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_RequiresFileName(string fileName)
    {
        Should.Throw<DomainException>(() => Plugin.Create(fileName, Acme, "1.0", [], []));
    }

    [Fact]
    public void Create_RequiresName()
    {
        Should.Throw<DomainException>(() => Plugin.Create("acme.dll", LocalizedName.Create(" ", " "), "1.0", [], []));
    }

    [Fact]
    public void Refresh_DeduplicatesKeysAndDefaultsVersion()
    {
        var plugin = Plugin.Create("acme.dll", Acme, "1.0", [], []);

        plugin.Refresh(LocalizedName.Create("Акме 2", "Acme 2"), " ", ["x", "x", " "], ["y"]);

        plugin.Name.En.ShouldBe("Acme 2");
        plugin.Name.Uk.ShouldBe("Акме 2");
        plugin.Version.ShouldBe("unknown");
        plugin.FactorKeys.ShouldBe(["x"]);
        plugin.SolverKeys.ShouldBe(["y"]);
    }

    [Fact]
    public void MarkFailed_ThenRefresh_RecoversPlugin()
    {
        var plugin = Plugin.Create("acme.dll", Acme, "1.0", [], []);

        plugin.MarkFailed("bad image");
        plugin.Loaded.ShouldBeFalse();
        plugin.LoadError.ShouldBe("bad image");

        plugin.Refresh(Acme, "1.0", [], []);
        plugin.Loaded.ShouldBeTrue();
        plugin.LoadError.ShouldBeNull();
    }

    [Fact]
    public void MarkMissing_ReportsMissingFile()
    {
        var plugin = Plugin.Create("acme.dll", Acme, "1.0", [], []);

        plugin.MarkMissing();

        plugin.Loaded.ShouldBeFalse();
        plugin.LoadError.ShouldNotBeNull();
    }

    [Fact]
    public void EnableAndDisable_ToggleFlag()
    {
        var plugin = Plugin.Create("acme.dll", Acme, "1.0", [], []);

        plugin.Disable();
        plugin.Enabled.ShouldBeFalse();

        plugin.Enable();
        plugin.Enabled.ShouldBeTrue();
    }

    [Fact]
    public void Create_CanStartSwitchedOff()
    {
        var plugin = Plugin.Create("ai.dll", Acme, "1.0", ["f"], [], enabled: false);

        plugin.Enabled.ShouldBeFalse();
        plugin.Loaded.ShouldBeTrue();
    }

    [Fact]
    public void Create_StartsSwitchedOnByDefault()
    {
        Plugin.Create("acme.dll", Acme, "1.0", ["f"], []).Enabled.ShouldBeTrue();
    }
}
