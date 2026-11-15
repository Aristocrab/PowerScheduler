using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations.Solvers;
using PowerScheduler.Application.Features.Factors.BuiltIn;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class LocalizedNamesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "powerscheduler-names-" + Guid.NewGuid().ToString("N"));

    public LocalizedNamesTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Loaded assemblies stay locked until the process exits.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }

    [Fact]
    public void Model_StoresPluginAndFactorNamesInTwoColumnsThatCanBeQueried()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused", npgsql => npgsql.UseNodaTime())
            .Options;
        using var context = new AppDbContext(options, SystemClock.Instance);

        var plugins = context.Plugins.OrderBy(p => p.Name.En).ToQueryString();
        var factors = context.Factors.OrderBy(f => f.Name.Uk).ToQueryString();

        plugins.ShouldContain("NameEn");
        plugins.ShouldContain("NameUk");
        factors.ShouldContain("NameUk");
        factors.ShouldContain("NameEn");
    }

    [Fact]
    public void LocalizedName_RequiresBothLanguagesAndTrims()
    {
        var name = LocalizedName.Create(" Погода ", " Weather ");

        name.Uk.ShouldBe("Погода");
        name.En.ShouldBe("Weather");
        Should.Throw<DomainException>(() => LocalizedName.Create(" ", "Weather"));
        Should.Throw<DomainException>(() => LocalizedName.Create("Погода", null));
        name.ShouldBe(LocalizedName.Create("Погода", "Weather"));
    }

    [Fact]
    public void FromComponent_AcceptsBothLanguages()
    {
        var names = new Dictionary<string, string> { ["uk"] = "Погода", ["en"] = "Weather" };

        var name = LocalizedNames.FromComponent(names, "Factor 'weather'");

        name.Uk.ShouldBe("Погода");
        name.En.ShouldBe("Weather");
    }

    [Theory]
    [InlineData("uk", "")]
    [InlineData("uk", " ")]
    [InlineData("en", "")]
    public void FromComponent_RejectsBlankNamesAndNamesTheOffender(string blankLanguage, string blank)
    {
        var names = new Dictionary<string, string> { ["uk"] = "Погода", ["en"] = "Weather" };
        names[blankLanguage] = blank;

        var error = Should.Throw<InvalidOperationException>(() => LocalizedNames.FromComponent(names, "Factor 'weather'"));

        error.Message.ShouldBe($"Factor 'weather' has no '{blankLanguage}' name.");
    }

    [Theory]
    [InlineData("uk")]
    [InlineData("en")]
    public void FromComponent_RejectsAMissingLanguage(string missing)
    {
        var names = new Dictionary<string, string> { ["uk"] = "Погода", ["en"] = "Weather" };
        names.Remove(missing);

        Should.Throw<InvalidOperationException>(() => LocalizedNames.FromComponent(names, "Solver 'x'"))
            .Message.ShouldContain($"'{missing}'");
        Should.Throw<InvalidOperationException>(() => LocalizedNames.FromComponent(null, "Solver 'x'"));
    }

    [Fact]
    public void FromAttribute_RequiresTheAttributeAndBothNames()
    {
        LocalizedNames.FromAttribute(new PluginDisplayNameAttribute("Акме", "Acme")).En.ShouldBe("Acme");
        Should.Throw<InvalidOperationException>(() => LocalizedNames.FromAttribute(null));
        Should.Throw<InvalidOperationException>(() => LocalizedNames.FromAttribute(new PluginDisplayNameAttribute("", "Acme")));
        Should.Throw<InvalidOperationException>(() => LocalizedNames.FromAttribute(new PluginDisplayNameAttribute("Акме", " ")));
    }

    [Fact]
    public void Loader_RejectsAnAssemblyWithoutAPluginDisplayName()
    {
        var path = Path.Combine(_folder, "contract-only.dll");
        File.Copy(typeof(IScheduleFactor).Assembly.Location, path);

        var plugin = PluginLoader.LoadFile(path);

        plugin.Error.ShouldNotBeNull();
        plugin.Error.ShouldContain("PluginDisplayName");
        plugin.Factors.ShouldBeEmpty();
    }

    [Fact]
    public void BuiltInComponents_DeclareBothNames()
    {
        WeatherFactor.Names["uk"].ShouldBe("Погода");
        PublicHolidaysFactor.Names["uk"].ShouldBe("Державні свята");
        DayTypeFactor.Names["uk"].ShouldBe("Тип дня");
        NightHoursFactor.Names["uk"].ShouldBe("Нічні години");
        WeightedGreedySolver.Names["uk"].ShouldBe("Зважений жадібний алгоритм");
        WeightedGreedySolver.Names["en"].ShouldBe("Weighted greedy");
        // The round-robin name is deliberately not translated.
        RoundRobinFairnessSolver.Names["uk"].ShouldBe("Round-robin fairness");
        RoundRobinFairnessSolver.Names["en"].ShouldBe("Round-robin fairness");
    }

    [Fact]
    public void Catalog_NamesComeFromTheComponents()
    {
        var byKey = BuiltInPluginCatalog.All.ToDictionary(p => p.Key);

        byKey["weather"].Name.ShouldBe(LocalizedName.Create("Погода", "Weather"));
        byKey["weighted-greedy"].Name.Uk.ShouldBe("Зважений жадібний алгоритм");
    }
}
