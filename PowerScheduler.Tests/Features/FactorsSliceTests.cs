using System.Net;
using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NodaTime;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Factors;
using PowerScheduler.Application.Features.Factors.BuiltIn;
using PowerScheduler.Application.Features.Factors.Dtos;
using PowerScheduler.Application.Features.Factors.Interfaces;
using PowerScheduler.Application.Features.Factors.Services;
using PowerScheduler.Application.Features.Factors.Validators;
using PowerScheduler.Domain.Entities;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class FactorsSliceTests
{
    private static readonly Instant Start = Instant.FromUtc(2026, 1, 3, 0, 0);

    private static FactorContext CreateContext(params int[] startHours)
    {
        var slots = startHours
            .Select((hour, index) => new SlotDescriptor
            {
                Index = index,
                Interval = new Interval(Start + Duration.FromHours(hour), Start + Duration.FromHours(hour + 1))
            })
            .ToList();

        return new FactorContext
        {
            RegionId = Guid.NewGuid(),
            RegionCode = "kyiv",
            TimeZone = DateTimeZone.Utc,
            Period = new Interval(Start, Start + Duration.FromDays(2)),
            Slots = slots
        };
    }

    [Theory]
    [InlineData(22, true)]
    [InlineData(23, true)]
    [InlineData(0, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(12, false)]
    [InlineData(21, false)]
    public void NightHours_IsNightBetween22And06(int hour, bool expected)
    {
        NightHoursFactor.IsNight(hour).ShouldBe(expected);
    }

    [Fact]
    public async Task NightHoursFactor_ScoresNightSlotsHigher()
    {
        var result = await new NightHoursFactor().EvaluateAsync(CreateContext(2, 12), CancellationToken.None);

        result.FactorKey.ShouldBe("night-hours");
        result.Scores.Select(s => s.Tolerance).ShouldBe([1.0, 0.0]);
    }

    [Fact]
    public async Task DayTypeFactor_ScoresWeekendsHigher()
    {
        var saturday = CreateContext(12);
        var monday = CreateContext(12 + 48);

        var weekend = await new DayTypeFactor().EvaluateAsync(saturday, CancellationToken.None);
        var weekday = await new DayTypeFactor().EvaluateAsync(monday, CancellationToken.None);

        weekend.Scores.Single().Tolerance.ShouldBe(1.0);
        weekday.Scores.Single().Tolerance.ShouldBe(0.0);
    }

    [Theory]
    [InlineData(20, 1.0)]
    [InlineData(-5, 0.0)]
    [InlineData(45, 0.0)]
    [InlineData(-30, 0.0)]
    [InlineData(7.5, 0.5)]
    public void WeatherFactor_ToleranceFallsWithTemperatureDeviation(double celsius, double expected)
    {
        WeatherFactor.ToleranceForTemperature(celsius).ShouldBe(expected, 1e-9);
    }

    [Fact]
    public async Task WeatherFactor_UsesNearestForecast()
    {
        var provider = new FakeWeatherProvider(
        [
            new WeatherForecast { Time = Start + Duration.FromHours(2), TemperatureCelsius = 20 },
            new WeatherForecast { Time = Start + Duration.FromHours(12), TemperatureCelsius = -5 }
        ]);
        var factor = new WeatherFactor(provider, NullLogger<WeatherFactor>.Instance);

        var result = await factor.EvaluateAsync(CreateContext(2, 12), CancellationToken.None);

        result.Scores.Select(s => s.Tolerance).ShouldBe([1.0, 0.0]);
    }

    [Fact]
    public async Task WeatherFactor_IsNeutralWhenForecastIsTooFarOrMissing()
    {
        var far = new FakeWeatherProvider(
            [new WeatherForecast { Time = Start + Duration.FromHours(30), TemperatureCelsius = 20 }]);
        var empty = new FakeWeatherProvider([]);

        var farResult = await new WeatherFactor(far, NullLogger<WeatherFactor>.Instance)
            .EvaluateAsync(CreateContext(2), CancellationToken.None);
        var emptyResult = await new WeatherFactor(empty, NullLogger<WeatherFactor>.Instance)
            .EvaluateAsync(CreateContext(2), CancellationToken.None);

        farResult.Scores.Single().Tolerance.ShouldBe(WeatherFactor.NeutralTolerance);
        emptyResult.Scores.Single().Tolerance.ShouldBe(WeatherFactor.NeutralTolerance);
    }

    [Fact]
    public async Task WeatherFactor_IsNeutralWhenProviderFails()
    {
        var factor = new WeatherFactor(new FakeWeatherProvider(null), NullLogger<WeatherFactor>.Instance);

        var result = await factor.EvaluateAsync(CreateContext(2, 3), CancellationToken.None);

        result.Scores.ShouldAllBe(s => s.Tolerance == WeatherFactor.NeutralTolerance);
    }

    [Fact]
    public void OpenMeteoParser_ReadsHourlyTemperatures_AndSkipsNulls()
    {
        const string json = """
            {"hourly":{"time":["2026-01-03T00:00","2026-01-03T01:00","2026-01-03T02:00"],
            "temperature_2m":[-1.5,null,3.0]}}
            """;

        var forecasts = OpenMeteoWeatherProvider.Parse(json);

        forecasts.Count.ShouldBe(2);
        forecasts[0].Time.ShouldBe(Instant.FromUtc(2026, 1, 3, 0, 0));
        forecasts[0].TemperatureCelsius.ShouldBe(-1.5);
        forecasts[1].Time.ShouldBe(Instant.FromUtc(2026, 1, 3, 2, 0));
    }

    [Fact]
    public void OpenMeteoParser_ReadsTheFeelsLikeTemperatureWhenThereIsOne()
    {
        const string json = """
            {"hourly":{"time":["2026-01-03T00:00","2026-01-03T01:00"],
            "temperature_2m":[-1.5,3.0],"apparent_temperature":[-5.0,null]}}
            """;

        var forecasts = OpenMeteoWeatherProvider.Parse(json);

        forecasts[0].ApparentTemperatureCelsius.ShouldBe(-5.0);
        forecasts[1].ApparentTemperatureCelsius.ShouldBeNull();
    }

    [Fact]
    public void OpenMeteoParser_ReturnsEmptyForUnexpectedPayload()
    {
        OpenMeteoWeatherProvider.Parse("{}").ShouldBeEmpty();
    }

    [Fact]
    public async Task OpenMeteoProvider_RequestsConfiguredLocationAndParsesResponse()
    {
        var handler = new StubHandler(
            HttpStatusCode.OK,
            """{"hourly":{"time":["2026-01-03T00:00"],"temperature_2m":[10.0]}}""");
        var provider = CreateProvider(handler);

        var forecasts = await provider.GetForecastAsync(
            "KYIV",
            new Interval(Start, Start + Duration.FromHours(48)),
            CancellationToken.None);

        forecasts.Single().TemperatureCelsius.ShouldBe(10.0);
        var query = handler.LastRequest.ShouldNotBeNull().RequestUri.ShouldNotBeNull().Query;
        query.ShouldContain("latitude=50.45");
        query.ShouldContain("longitude=30.52");
        query.ShouldContain("start_date=2026-01-03");
        query.ShouldContain("end_date=2026-01-04");
    }

    [Fact]
    public async Task OpenMeteoProvider_ReturnsEmptyForUnknownRegion_WithoutCallingApi()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{}");
        var provider = CreateProvider(handler);

        var forecasts = await provider.GetForecastAsync(
            "unknown",
            new Interval(Start, Start + Duration.FromHours(1)),
            CancellationToken.None);

        forecasts.ShouldBeEmpty();
        handler.LastRequest.ShouldBeNull();
    }

    [Fact]
    public async Task OpenMeteoProvider_ThrowsOnHttpFailure()
    {
        var provider = CreateProvider(new StubHandler(HttpStatusCode.BadRequest, "{}"));

        await Should.ThrowAsync<HttpRequestException>(() => provider.GetForecastAsync(
            "kyiv",
            new Interval(Start, Start + Duration.FromHours(1)),
            CancellationToken.None));
    }

    [Fact]
    public void BuiltInFactors_AreRegisteredWithUniqueValidKeys()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IClock>(SystemClock.Instance);
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql("Host=localhost;Database=unused", npgsql => npgsql.UseNodaTime()));
        services.AddSingleton<IWeatherProvider>(new FakeWeatherProvider([]));
        services.AddBuiltInFactors();

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var factors = scope.ServiceProvider.GetServices<IScheduleFactor>().ToList();

        factors.Select(f => f.Key).ShouldBe(
            ["weather", "public-holidays", "day-type", "night-hours"],
            ignoreOrder: true);
        factors.ShouldAllBe(f => PluginKey.IsValid(f.Key) && f.DefaultWeight >= 0 && f.DefaultWeight <= 1);

        foreach (var factor in factors)
        {
            scope.ServiceProvider.GetRequiredKeyedService<IScheduleFactor>(factor.Key).Key.ShouldBe(factor.Key);
        }
    }

    [Fact]
    public void Factor_AdaptsToResponseWithWeight()
    {
        var factor = Factor.Create("weather", PowerScheduler.Domain.Entities.Shared.LocalizedName.Create("Погода", "Weather"), 0.4);

        var response = factor.Adapt<FactorResponse>();

        response.Key.ShouldBe("weather");
        response.Weight.Value.ShouldBe(0.4);
        response.Weight.Enabled.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0.0, true)]
    [InlineData(1.0, true)]
    [InlineData(-0.1, false)]
    [InlineData(1.1, false)]
    [InlineData(double.NaN, false)]
    public void UpdateFactorWeightValidator_ChecksRange(double weight, bool valid)
    {
        new UpdateFactorWeightRequestValidator()
            .Validate(new UpdateFactorWeightRequest { Weight = weight, Enabled = true })
            .IsValid.ShouldBe(valid);
    }

    private static OpenMeteoWeatherProvider CreateProvider(StubHandler handler)
    {
        var options = Options.Create(new WeatherOptions
        {
            Locations = new Dictionary<string, WeatherLocation>(StringComparer.OrdinalIgnoreCase)
            {
                ["kyiv"] = new() { Latitude = 50.45, Longitude = 30.52 }
            }
        });

        return new OpenMeteoWeatherProvider(new HttpClient(handler), options);
    }

    private sealed class FakeWeatherProvider : IWeatherProvider
    {
        private readonly IReadOnlyList<WeatherForecast>? _forecasts;

        public FakeWeatherProvider(IReadOnlyList<WeatherForecast>? forecasts)
        {
            _forecasts = forecasts;
        }

        public Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(
            string regionCode,
            Interval period,
            CancellationToken cancellationToken) =>
            _forecasts is null
                ? throw new HttpRequestException("unavailable")
                : Task.FromResult(_forecasts);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public StubHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });
        }
    }
}
