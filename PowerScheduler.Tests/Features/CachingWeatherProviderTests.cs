using Microsoft.Extensions.Caching.Memory;
using NodaTime;
using PowerScheduler.Application.Features.Factors.Interfaces;
using PowerScheduler.Application.Features.Factors.Services;
using Shouldly;
using Xunit;

namespace PowerScheduler.Tests.Features;

public class CachingWeatherProviderTests
{
    private static readonly Instant Start = Instant.FromUtc(2026, 11, 15, 10, 0);

    [Fact]
    public async Task SameDaysAreAskedOnce_EvenWhenTheMinuteDiffers()
    {
        var inner = new CountingProvider();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var provider = new CachingWeatherProvider(inner, cache);

        await provider.GetForecastAsync("kyiv", new Interval(Start, Start.Plus(Duration.FromHours(5))), CancellationToken.None);
        await provider.GetForecastAsync("kyiv", new Interval(Start.Plus(Duration.FromMinutes(1)), Start.Plus(Duration.FromHours(5))), CancellationToken.None);

        inner.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task OtherRegionOrOtherDays_AreAskedSeparately()
    {
        var inner = new CountingProvider();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var provider = new CachingWeatherProvider(inner, cache);
        var period = new Interval(Start, Start.Plus(Duration.FromHours(5)));

        await provider.GetForecastAsync("kyiv", period, CancellationToken.None);
        await provider.GetForecastAsync("lviv", period, CancellationToken.None);
        await provider.GetForecastAsync("kyiv", new Interval(Start, Start.Plus(Duration.FromDays(2))), CancellationToken.None);

        inner.Calls.ShouldBe(3);
    }

    [Fact]
    public async Task FailedAnswers_AreNotRemembered()
    {
        var inner = new CountingProvider { Fail = true };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var provider = new CachingWeatherProvider(inner, cache);
        var period = new Interval(Start, Start.Plus(Duration.FromHours(5)));

        await Should.ThrowAsync<HttpRequestException>(() => provider.GetForecastAsync("kyiv", period, CancellationToken.None));
        inner.Fail = false;
        await provider.GetForecastAsync("kyiv", period, CancellationToken.None);

        inner.Calls.ShouldBe(2);
    }

    private sealed class CountingProvider : IWeatherProvider
    {
        public int Calls { get; private set; }

        public bool Fail { get; set; }

        public Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(string regionCode, Interval period, CancellationToken cancellationToken)
        {
            Calls++;
            return Fail
                ? throw new HttpRequestException("down")
                : Task.FromResult<IReadOnlyList<WeatherForecast>>([]);
        }
    }
}
