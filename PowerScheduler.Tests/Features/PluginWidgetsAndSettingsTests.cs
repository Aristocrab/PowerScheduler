using Microsoft.EntityFrameworkCore;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class PluginWidgetsAndSettingsTests
{
    private static Dictionary<string, string> Names(string name) => new()
    {
        [PluginLanguages.Ukrainian] = name,
        [PluginLanguages.English] = name
    };

    private sealed class StubWidget : IDashboardWidget
    {
        public StubWidget(string key)
        {
            Key = key;
        }

        public string Key { get; }

        public IReadOnlyDictionary<string, string> DisplayNames => Names(Key);

        public Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken) =>
            Task.FromResult<WidgetContent>(new TextWidgetContent { Text = "hello" });
    }

    private sealed class StubSettings : IPluginSettings
    {
        public StubSettings(params SettingField[] fields)
        {
            Fields = fields;
        }

        public IReadOnlyList<SettingField> Fields { get; }
    }

    private static SettingField Field(
        string key,
        SettingFieldType type,
        bool required = false,
        string? @default = null,
        double? min = null,
        double? max = null,
        params string[] options) => new()
    {
        Key = key,
        DisplayNames = Names(key),
        Type = type,
        Required = required,
        Default = @default,
        Min = min,
        Max = max,
        Options = options.Select(option => new SettingOption { Value = option, DisplayNames = Names(option) }).ToList()
    };

    private static LoadedPlugin Candidate(string file, params IDashboardWidget[] widgets) => new()
    {
        FileName = file,
        Name = LocalizedName.Create(file, file),
        Version = "1.0.0.0",
        Widgets = widgets
    };

    // ---- widgets in the registry ----

    [Fact]
    public void Registry_KeepsWidgetsAndRejectsADuplicateKey()
    {
        var registry = new PluginRegistry([], []);

        registry.Register(Candidate("a.dll", new StubWidget("forecast")));
        var second = registry.Register(Candidate("b.dll", new StubWidget("forecast"), new StubWidget("other")));

        registry.IsWidgetKeyTaken("forecast").ShouldBeTrue();
        registry.Widgets.Select(widget => widget.Key).ShouldBe(["forecast", "other"]);
        second.Widgets.Select(widget => widget.Key).ShouldBe(["other"]);
        second.Warnings.ShouldContain(warning => warning.Contains("'forecast'") && warning.Contains("already registered"));
    }

    [Fact]
    public void Registry_RejectsAWidgetKeyThatIsNotKebabCase()
    {
        var registry = new PluginRegistry([], []);

        var registered = registry.Register(Candidate("a.dll", new StubWidget("Not Valid")));

        registered.Widgets.ShouldBeEmpty();
        registry.Widgets.ShouldBeEmpty();
    }

    [Fact]
    public void Registry_ForgetsTheWidgetsOfARemovedPlugin()
    {
        var registry = new PluginRegistry([], []);
        registry.Register(Candidate("a.dll", new StubWidget("forecast")));

        registry.Unregister("a.dll").ShouldBeTrue();

        registry.Widgets.ShouldBeEmpty();
        registry.IsWidgetKeyTaken("forecast").ShouldBeFalse();
    }

    [Fact]
    public void Registry_KeepsTheSettingsDeclarationOfAnAcceptedPlugin()
    {
        var registry = new PluginRegistry([], []);
        var settings = new StubSettings(Field("city", SettingFieldType.Text));

        var registered = registry.Register(new LoadedPlugin
        {
            FileName = "a.dll",
            Name = LocalizedName.Create("a", "a"),
            Version = "1",
            SettingsProvider = settings
        });

        registered.SettingsProvider.ShouldBeSameAs(settings);
    }

    // ---- what a plugin may declare ----

    [Fact]
    public void Declaration_AcceptsAllFieldTypes()
    {
        var settings = new StubSettings(
            Field("city", SettingFieldType.Text, required: true, @default: "Kyiv"),
            Field("days", SettingFieldType.Number, @default: "3", min: 1, max: 7),
            Field("verbose", SettingFieldType.Toggle, @default: "false"),
            Field("units", SettingFieldType.Select, @default: "metric", options: ["metric", "imperial"]),
            Field("api-key", SettingFieldType.Secret));

        Should.NotThrow(() => PluginSettingsRules.Validate(settings));
    }

    [Fact]
    public void Declaration_RejectsABadKey()
    {
        var settings = new StubSettings(Field("Bad Key", SettingFieldType.Text));

        Should.Throw<InvalidOperationException>(() => PluginSettingsRules.Validate(settings)).Message.ShouldContain("kebab-case");
    }

    [Fact]
    public void Declaration_RejectsADuplicateKey()
    {
        var settings = new StubSettings(Field("city", SettingFieldType.Text), Field("city", SettingFieldType.Number));

        Should.Throw<InvalidOperationException>(() => PluginSettingsRules.Validate(settings)).Message.ShouldContain("twice");
    }

    [Fact]
    public void Declaration_RejectsASelectionWithoutOptions()
    {
        var settings = new StubSettings(Field("units", SettingFieldType.Select));

        Should.Throw<InvalidOperationException>(() => PluginSettingsRules.Validate(settings)).Message.ShouldContain("without options");
    }

    [Fact]
    public void Declaration_RejectsAMinimumAboveTheMaximum()
    {
        var settings = new StubSettings(Field("days", SettingFieldType.Number, min: 5, max: 1));

        Should.Throw<InvalidOperationException>(() => PluginSettingsRules.Validate(settings)).Message.ShouldContain("minimum");
    }

    [Fact]
    public void Declaration_RejectsADefaultOnASecret()
    {
        var settings = new StubSettings(Field("api-key", SettingFieldType.Secret, @default: "x"));

        Should.Throw<InvalidOperationException>(() => PluginSettingsRules.Validate(settings)).Message.ShouldContain("secret");
    }

    [Fact]
    public void Declaration_RejectsADefaultThatDoesNotFit()
    {
        var settings = new StubSettings(Field("days", SettingFieldType.Number, @default: "12", min: 1, max: 7));

        Should.Throw<InvalidOperationException>(() => PluginSettingsRules.Validate(settings)).Message.ShouldContain("default");
    }

    [Fact]
    public void Declaration_RejectsAFieldWithoutBothNames()
    {
        var field = new SettingField
        {
            Key = "city",
            DisplayNames = new Dictionary<string, string> { [PluginLanguages.English] = "City" },
            Type = SettingFieldType.Text
        };

        Should.Throw<InvalidOperationException>(() => PluginSettingsRules.Validate(new StubSettings(field)));
    }

    // ---- what an administrator may type ----

    [Theory]
    [InlineData(SettingFieldType.Number, "3", null)]
    [InlineData(SettingFieldType.Number, "3.5", null)]
    [InlineData(SettingFieldType.Number, "abc", "Not a number.")]
    [InlineData(SettingFieldType.Number, "NaN", "Not a number.")]
    [InlineData(SettingFieldType.Number, "0", "At least 1.")]
    [InlineData(SettingFieldType.Number, "8", "At most 7.")]
    [InlineData(SettingFieldType.Toggle, "true", null)]
    [InlineData(SettingFieldType.Toggle, "yes", "Must be true or false.")]
    [InlineData(SettingFieldType.Select, "metric", null)]
    [InlineData(SettingFieldType.Select, "kelvin", "Not one of the options.")]
    [InlineData(SettingFieldType.Text, "Kyiv", null)]
    [InlineData(SettingFieldType.Secret, "token", null)]
    public void Values_AreCheckedAgainstTheField(SettingFieldType type, string value, string? expected)
    {
        var field = Field("f", type, min: 1, max: 7, options: ["metric", "imperial"]);

        PluginSettingsRules.CheckValue(field, value).ShouldBe(expected);
    }

    [Fact]
    public void Values_AnEmptyValueIsOnlyAProblemForARequiredField()
    {
        PluginSettingsRules.CheckValue(Field("a", SettingFieldType.Text), "  ").ShouldBeNull();
        PluginSettingsRules.CheckValue(Field("a", SettingFieldType.Text, required: true), "").ShouldBe("A value is required.");
    }

    [Fact]
    public void Values_TooLongTextIsRefused()
    {
        var text = Field("a", SettingFieldType.Text);

        PluginSettingsRules.CheckValue(text, new string('x', PluginSettingsRules.MaxTextLength + 1)).ShouldNotBeNull();
        PluginSettingsRules.CheckValue(text, new string('x', PluginSettingsRules.MaxTextLength)).ShouldBeNull();
    }

    // ---- what the plugin reads back ----

    [Fact]
    public void PluginSettings_ReadsTypedValuesAndNullForTheRest()
    {
        var settings = new PluginSettings(new Dictionary<string, string>
        {
            ["city"] = "Lviv",
            ["days"] = "2.5",
            ["verbose"] = "true",
            ["broken"] = "not-a-number"
        });

        settings.GetString("city").ShouldBe("Lviv");
        settings.GetNumber("days").ShouldBe(2.5);
        settings.GetBool("verbose").ShouldBe(true);
        settings.GetNumber("broken").ShouldBeNull();
        settings.GetBool("city").ShouldBeNull();
        settings.GetString("missing").ShouldBeNull();
        PluginSettings.Empty.GetString("city").ShouldBeNull();
    }

    [Fact]
    public void Contexts_HaveEmptySettingsUnlessGivenSome()
    {
        var factor = new FactorContext
        {
            RegionId = Guid.NewGuid(),
            RegionCode = "UA-30",
            TimeZone = DateTimeZone.Utc,
            Period = new Interval(Instant.FromUtc(2026, 1, 1, 0, 0), Instant.FromUtc(2026, 1, 2, 0, 0)),
            Slots = []
        };

        factor.Settings.ShouldBeSameAs(PluginSettings.Empty);
    }

    // ---- what a widget may return ----

    [Fact]
    public void Content_AStatKeepsItsFields()
    {
        var response = PluginWidgetsService.ToResponse(new StatWidgetContent
        {
            Label = "Temp",
            Value = "-3 °C",
            Hint = "feels like -8",
            Tone = WidgetTone.Warning
        });

        response.Kind.ShouldBe("stat");
        response.Label.ShouldBe("Temp");
        response.Value.ShouldBe("-3 °C");
        response.Hint.ShouldBe("feels like -8");
        response.Tone.ShouldBe("warning");
    }

    [Fact]
    public void Content_ATableNeedsACellPerColumn()
    {
        var good = PluginWidgetsService.ToResponse(new TableWidgetContent
        {
            Columns = ["A", "B"],
            Rows = [["1", "2"], ["3", "4"]]
        });

        good.Kind.ShouldBe("table");
        good.Rows!.Count.ShouldBe(2);

        Should.Throw<InvalidOperationException>(() => PluginWidgetsService.ToResponse(new TableWidgetContent
        {
            Columns = ["A", "B"],
            Rows = [["1"]]
        }));
    }

    [Fact]
    public void Content_ATableAndABarChartHaveSizeLimits()
    {
        var manyRows = Enumerable.Range(0, 51).Select(_ => (IReadOnlyList<string>)["x"]).ToList();
        Should.Throw<InvalidOperationException>(() =>
            PluginWidgetsService.ToResponse(new TableWidgetContent { Columns = ["A"], Rows = manyRows }));

        var manyBars = Enumerable.Range(0, 31).Select(i => new BarPoint { Label = $"b{i}", Value = i }).ToList();
        Should.Throw<InvalidOperationException>(() => PluginWidgetsService.ToResponse(new BarChartWidgetContent { Bars = manyBars }));
    }

    [Fact]
    public void Content_ABarChartRefusesNumbersThatAreNotFinite()
    {
        Should.Throw<InvalidOperationException>(() => PluginWidgetsService.ToResponse(new BarChartWidgetContent
        {
            Bars = [new BarPoint { Label = "x", Value = double.NaN }]
        }));
    }

    [Fact]
    public void Content_LongTextIsCutInsteadOfFloodingThePage()
    {
        var response = PluginWidgetsService.ToResponse(new TextWidgetContent { Text = new string('x', 5000), Items = ["a", "b"] });

        response.Kind.ShouldBe("text");
        response.Text!.Length.ShouldBe(2000);
        response.Items.ShouldBe(["a", "b"]);
    }

    [Fact]
    public void Content_NothingOrAnUnknownShapeIsAnError()
    {
        Should.Throw<InvalidOperationException>(() => PluginWidgetsService.ToResponse(null));
        Should.Throw<InvalidOperationException>(() => PluginWidgetsService.ToResponse(new UnknownContent()));
    }

    private sealed class UnknownContent : WidgetContent;

    // ---- storage ----

    [Fact]
    public void Storage_ValuesLiveInTheirOwnTableAndAreUniquePerPluginAndKey()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused", npgsql => npgsql.UseNodaTime())
            .Options;
        using var context = new AppDbContext(options, SystemClock.Instance);

        var entity = context.Model.FindEntityType(typeof(PluginSettingValue))!;

        entity.GetTableName().ShouldBe("plugin_setting_values");
        entity.GetIndexes().ShouldContain(index =>
            index.IsUnique && index.Properties.Select(property => property.Name).SequenceEqual(new[] { "PluginId", "Key" }));
    }

    [Fact]
    public void Storage_ASettingValueNeedsAKeyAndAReasonableLength()
    {
        var plugin = Guid.NewGuid();

        PluginSettingValue.Create(plugin, "city", "Kyiv", isSecret: false).Value.ShouldBe("Kyiv");
        Should.Throw<DomainException>(() => PluginSettingValue.Create(plugin, " ", "x", false));
        Should.Throw<DomainException>(() =>
            PluginSettingValue.Create(plugin, "city", new string('x', PluginSettingValue.ValueMaxLength + 1), false));
    }
}
