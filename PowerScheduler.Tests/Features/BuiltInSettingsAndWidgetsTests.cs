using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NodaTime;
using PowerScheduler.Application.Features.Factors;
using PowerScheduler.Application.Features.Factors.BuiltIn;
using PowerScheduler.Application.Features.Factors.Interfaces;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Calculations;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class BuiltInSettingsAndWidgetsTests
{
    private static readonly Instant Midnight = Instant.FromUtc(2026, 1, 15, 0, 0);

    private static FactorContext DayOfHours(PluginSettings? settings = null) => new()
    {
        RegionId = Guid.NewGuid(),
        RegionCode = "UA-46",
        TimeZone = DateTimeZone.Utc,
        Period = new Interval(Midnight, Midnight.Plus(Duration.FromHours(24))),
        Slots =
        [
            .. Enumerable.Range(0, 24).Select(hour => new SlotDescriptor
            {
                Index = hour,
                Interval = new Interval(Midnight.Plus(Duration.FromHours(hour)), Midnight.Plus(Duration.FromHours(hour + 1)))
            })
        ],
        Settings = settings ?? PluginSettings.Empty
    };

    private static PluginSettings Settings(params (string Key, string Value)[] values) =>
        new(values.ToDictionary(pair => pair.Key, pair => pair.Value));

    // ---- night hours ----

    [Theory]
    [InlineData(23, 22, 6, true)]
    [InlineData(3, 22, 6, true)]
    [InlineData(12, 22, 6, false)]
    [InlineData(6, 22, 6, false)]
    [InlineData(22, 22, 6, true)]
    [InlineData(1, 0, 5, true)]
    [InlineData(5, 0, 5, false)]
    [InlineData(10, 8, 18, true)]
    [InlineData(18, 8, 18, false)]
    [InlineData(5, 7, 7, false)]
    [InlineData(7, 7, 7, false)]
    public void NightHours_TheNightMayRunThroughMidnight(int hour, int start, int end, bool expected)
    {
        NightHoursFactor.IsNight(hour, start, end).ShouldBe(expected);
    }

    [Fact]
    public async Task NightHours_UseTheStartAndEndFromTheSettings()
    {
        var factor = new NightHoursFactor();

        var defaults = await factor.EvaluateAsync(DayOfHours(), TestContext.Current.CancellationToken);
        var custom = await factor.EvaluateAsync(
            DayOfHours(Settings((NightHoursSettings.StartHourKey, "20"), (NightHoursSettings.EndHourKey, "8"))),
            TestContext.Current.CancellationToken);

        defaults.Scores.Count(score => score.Tolerance > 0.5).ShouldBe(8);
        custom.Scores.Count(score => score.Tolerance > 0.5).ShouldBe(12);
        custom.Scores.Single(score => score.SlotIndex == 7).Tolerance.ShouldBe(1.0);
        custom.Scores.Single(score => score.SlotIndex == 8).Tolerance.ShouldBe(0.0);
        custom.Scores.Single(score => score.SlotIndex == 20).Tolerance.ShouldBe(1.0);
    }

    // ---- weather ----

    [Fact]
    public void Weather_TheCurveFollowsTheComfortAndTheDeviation()
    {
        WeatherFactor.ToleranceForTemperature(20).ShouldBe(1.0);
        WeatherFactor.ToleranceForTemperature(15, 15, 10).ShouldBe(1.0);
        WeatherFactor.ToleranceForTemperature(25, 15, 10).ShouldBe(0.0);
        WeatherFactor.ToleranceForTemperature(20, 15, 10).ShouldBe(0.5, 1e-9);
        WeatherFactor.ToleranceForTemperature(-30, 15, 10).ShouldBe(0.0);
    }

    [Fact]
    public async Task Weather_TheFactorUsesTheSettings()
    {
        var provider = new FakeWeatherProvider(("UA-46", 10.0));
        var factor = new WeatherFactor(provider, Microsoft.Extensions.Logging.Abstractions.NullLogger<WeatherFactor>.Instance);

        var byDefault = await factor.EvaluateAsync(DayOfHours(), TestContext.Current.CancellationToken);
        var strict = await factor.EvaluateAsync(
            DayOfHours(Settings((WeatherSettings.ComfortKey, "10"), (WeatherSettings.DeviationKey, "5"))),
            TestContext.Current.CancellationToken);

        byDefault.Scores[12].Tolerance.ShouldBe(WeatherFactor.ToleranceForTemperature(10), 1e-9);
        strict.Scores[12].Tolerance.ShouldBe(1.0);
    }

    // ---- what the built-in plugins declare ----

    [Fact]
    public void TheBuiltInSettingsAreValidDeclarations()
    {
        Should.NotThrow(() => PluginSettingsRules.Validate(new NightHoursSettings()));
        Should.NotThrow(() => PluginSettingsRules.Validate(new WeatherSettings()));
    }

    private static IPluginRegistry BuiltInRegistry()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IWeatherProvider>(new FakeWeatherProvider());
        services.AddBuiltInFactors();
        services.AddBuiltInSolvers();
        services.AddPlugins([]);
        return services.BuildServiceProvider().GetRequiredService<IPluginRegistry>();
    }

    [Fact]
    public void TheBuiltInPluginsAreInTheRegistryLikeAnyOther()
    {
        var registry = BuiltInRegistry();

        registry.Plugins.Count.ShouldBe(BuiltInPluginCatalog.All.Count);
        registry.Plugins.ShouldAllBe(plugin => plugin.IsBuiltIn && plugin.FileName.StartsWith("built-in:", StringComparison.Ordinal));
        registry.Factors.Count.ShouldBe(4);
        registry.Solvers.Count.ShouldBe(2);

        var weather = registry.Plugins.Single(plugin => plugin.FileName == "built-in:" + WeatherFactor.FactorKey);
        weather.Factors.Select(factor => factor.Key).ShouldBe([WeatherFactor.FactorKey]);
        weather.Widgets.Select(widget => widget.Key).ShouldBe([WeatherWidget.WidgetKey]);
        weather.SettingsProvider.ShouldBeOfType<WeatherSettings>();
        registry.Plugins.Single(plugin => plugin.FileName == "built-in:" + NightHoursFactor.FactorKey)
            .SettingsProvider.ShouldBeOfType<NightHoursSettings>();
        registry.Plugins.Single(plugin => plugin.FileName == "built-in:" + DayTypeFactor.FactorKey).SettingsProvider.ShouldBeNull();
    }

    [Fact]
    public void APluginCannotTakeTheKeysOfABuiltInPlugin()
    {
        var registry = BuiltInRegistry();

        registry.IsFactorKeyTaken(WeatherFactor.FactorKey).ShouldBeTrue();
        registry.IsSolverKeyTaken("weighted-greedy").ShouldBeTrue();
        registry.IsWidgetKeyTaken(WeatherWidget.WidgetKey).ShouldBeTrue();

        var registered = registry.Register(new LoadedPlugin
        {
            FileName = "x.dll",
            Name = PowerScheduler.Domain.Entities.Shared.LocalizedName.Create("x", "x"),
            Version = "1",
            Widgets = [new BorrowedKeyWidget()]
        });

        registered.Widgets.ShouldBeEmpty();
        registered.Warnings.ShouldContain(warning => warning.Contains("already registered", StringComparison.Ordinal));
    }

    // ---- the weather widget ----

    private static RegionSnapshot Region(string code, string name) => new()
    {
        Code = code,
        Name = name,
        NameEnglish = RegionEnglishNames.For(code, name),
        QueueCount = 0,
        QueuesWithoutPowerNow = 0,
        OutageLoadMw = 0m,
        Queues = []
    };

    private static WeatherWidget WidgetWith(FakeWeatherProvider weather)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IWeatherProvider>(weather);
        return new WeatherWidget(services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>());
    }

    private static WidgetContext WidgetContextFor(string language, PluginSettings? settings, params RegionSnapshot[] regions) => new()
    {
        Language = language,
        Now = Midnight.Plus(Duration.FromHours(12)),
        Regions = regions,
        Settings = settings ?? PluginSettings.Empty
    };

    [Fact]
    public async Task WeatherWidget_ShowsOneValue_TheAverageTemperatureAndHowItFeels()
    {
        // every fake reading feels 4 degrees colder than the air
        var widget = WidgetWith(new FakeWeatherProvider(("UA-46", 10.0), ("UA-30", 4.0), ("UA-51", 7.0)));

        var content = await widget.BuildAsync(
            WidgetContextFor("uk", null, Region("UA-46", "Львівська область"), Region("UA-30", "м. Київ"), Region("UA-51", "Одеська область")),
            TestContext.Current.CancellationToken);

        var stat = content.ShouldBeOfType<StatWidgetContent>();
        stat.Label.ShouldBe("Погода в Україні");
        stat.Value.ShouldBe("+7 °C");
        stat.Hint.ShouldBe("Відчувається як +3 °C");
    }

    [Fact]
    public void WeatherWidget_IsACardInTheRowOfKeyFigures()
    {
        WidgetWith(new FakeWeatherProvider()).Size.ShouldBe(WidgetSize.Small);
    }

    [Fact]
    public async Task WeatherWidget_WritesEnglish_AndShowsMinusForFrost()
    {
        var widget = WidgetWith(new FakeWeatherProvider(("UA-46", -6.0), ("UA-30", -8.0)));

        var content = await widget.BuildAsync(
            WidgetContextFor("en", null, Region("UA-46", "Львівська область"), Region("UA-30", "м. Київ")),
            TestContext.Current.CancellationToken);

        var stat = content.ShouldBeOfType<StatWidgetContent>();
        stat.Label.ShouldBe("Weather in Ukraine");
        stat.Value.ShouldBe("-7 °C");
        stat.Hint.ShouldBe("Feels like -11 °C");
    }

    [Fact]
    public async Task WeatherWidget_LeavesOutTheHintWhenThereIsNoFeelsLikeValue()
    {
        var widget = WidgetWith(new FakeWeatherProvider(("UA-46", 2.0)) { WithApparent = false });

        var content = await widget.BuildAsync(
            WidgetContextFor("uk", null, Region("UA-46", "Львівська область")),
            TestContext.Current.CancellationToken);

        var stat = content.ShouldBeOfType<StatWidgetContent>();
        stat.Value.ShouldBe("+2 °C");
        stat.Hint.ShouldBeNull();
    }

    [Fact]
    public async Task WeatherWidget_SaysSoWhenThereIsNoForecast()
    {
        var widget = WidgetWith(new FakeWeatherProvider());

        var content = await widget.BuildAsync(
            WidgetContextFor("en", null, Region("UA-46", "Львівська область")),
            TestContext.Current.CancellationToken);

        content.ShouldBeOfType<TextWidgetContent>().Text.ShouldBe("No forecast is available right now.");
    }

    [Fact]
    public async Task WeatherWidget_ARegionWhoseServiceFailsIsLeftOutInsteadOfBreakingTheWidget()
    {
        var widget = WidgetWith(new FakeWeatherProvider(("UA-46", 5.0)) { FailingCode = "UA-30" });

        var content = await widget.BuildAsync(
            WidgetContextFor("uk", null, Region("UA-46", "Львівська область"), Region("UA-30", "м. Київ")),
            TestContext.Current.CancellationToken);

        content.ShouldBeOfType<StatWidgetContent>().Value.ShouldBe("+5 °C");
    }

    [Fact]
    public void EveryRegionHasWeatherCoordinatesInTheShippedConfiguration()
    {
        // Without coordinates the weather provider returns nothing for a region, and the factor quietly stays neutral.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PowerScheduler.slnx")))
        {
            directory = directory.Parent;
        }

        directory.ShouldNotBeNull();
        using var document = System.Text.Json.JsonDocument.Parse(
            File.ReadAllText(Path.Combine(directory.FullName, "PowerScheduler.WebApi", "appsettings.json")));
        var locations = document.RootElement.GetProperty("Weather").GetProperty("Locations")
            .EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var region in PowerScheduler.Application.Features.Regions.DefaultRegionCatalog.All)
        {
            locations.ShouldContainKey(region.Code);
            var latitude = locations[region.Code].GetProperty("Latitude").GetDouble();
            var longitude = locations[region.Code].GetProperty("Longitude").GetDouble();
            latitude.ShouldBeInRange(43.0, 53.0, region.Code);
            longitude.ShouldBeInRange(21.0, 41.0, region.Code);
        }
    }

    [Fact]
    public void RegionEnglishNames_FallBackToTheGivenName()
    {
        RegionEnglishNames.For("UA-46", "x").ShouldBe("Lviv Oblast");
        RegionEnglishNames.For("ua_46", "x").ShouldBe("Lviv Oblast");
        RegionEnglishNames.For("UA-99", "Невідомий").ShouldBe("Невідомий");
    }

    private sealed class BorrowedKeyWidget : IDashboardWidget
    {
        public string Key => WeatherWidget.WidgetKey;

        public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
        {
            [PluginLanguages.Ukrainian] = "x",
            [PluginLanguages.English] = "x"
        };

        public Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken) =>
            Task.FromResult<WidgetContent>(new TextWidgetContent { Text = "x" });
    }

    private sealed class FakeWeatherProvider : IWeatherProvider
    {
        private readonly Dictionary<string, double> _temperatures;

        public FakeWeatherProvider(params (string Code, double Celsius)[] temperatures)
        {
            _temperatures = temperatures.ToDictionary(pair => pair.Code, pair => pair.Celsius);
        }

        public string? FailingCode { get; init; }

        /// <summary>When true every reading also has a "feels like" value, 4 degrees below the air temperature.</summary>
        public bool WithApparent { get; init; } = true;

        public Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(string regionCode, Interval period, CancellationToken cancellationToken)
        {
            if (regionCode == FailingCode)
            {
                throw new HttpRequestException("down");
            }

            IReadOnlyList<WeatherForecast> forecasts = _temperatures.TryGetValue(regionCode, out var celsius)
                ? Enumerable.Range(0, 24)
                    .Select(hour => new WeatherForecast
                    {
                        Time = Midnight.Plus(Duration.FromHours(hour)),
                        TemperatureCelsius = celsius,
                        ApparentTemperatureCelsius = WithApparent ? celsius - 4 : null
                    })
                    .ToList()
                : [];
            return Task.FromResult(forecasts);
        }
    }
}
