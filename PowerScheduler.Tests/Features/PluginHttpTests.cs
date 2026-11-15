using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class PluginHttpTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("127.1.2.3")]
    [InlineData("0.0.0.0")]
    [InlineData("10.0.0.5")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.10")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("::1")]
    [InlineData("::")]
    [InlineData("fe80::1")]
    [InlineData("fc00::1")]
    [InlineData("fd12:3456::1")]
    [InlineData("ff02::1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("::ffff:10.1.2.3")]
    public void InternalAddressesAreBlocked(string address)
    {
        PluginHttp.IsBlocked(IPAddress.Parse(address)).ShouldBeTrue();
    }

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("1.1.1.1")]
    [InlineData("172.15.0.1")]
    [InlineData("172.32.0.1")]
    [InlineData("100.63.0.1")]
    [InlineData("93.184.216.34")]
    [InlineData("2606:4700:4700::1111")]
    public void PublicAddressesAreAllowed(string address)
    {
        PluginHttp.IsBlocked(IPAddress.Parse(address)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("http://127.0.0.1:9/")]
    [InlineData("http://localhost:9/")]
    [InlineData("http://[::1]:9/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("http://192.168.0.1/")]
    public async Task TheGuardedClientRefusesInternalAddresses(string url)
    {
        using var client = new HttpClient(PluginHttp.CreateHandler()) { Timeout = TimeSpan.FromSeconds(5) };

        var exception = await Should.ThrowAsync<HttpRequestException>(() => client.GetAsync(url, TestContext.Current.CancellationToken));

        exception.GetBaseException().Message.ShouldContain("public address");
    }

    [Fact]
    public async Task AContextBuiltWithoutHttpRefusesEveryRequest_AndHasANullLogger()
    {
        var context = new FactorContext
        {
            RegionId = Guid.NewGuid(),
            RegionCode = "UA-99",
            TimeZone = NodaTime.DateTimeZone.Utc,
            Period = new NodaTime.Interval(NodaTime.Instant.FromUtc(2026, 1, 1, 0, 0), NodaTime.Instant.FromUtc(2026, 1, 2, 0, 0)),
            Slots = []
        };

        context.Logger.ShouldBeSameAs(NullLogger.Instance);
        context.Logger.IsEnabled(LogLevel.Error).ShouldBeFalse();
        await Should.ThrowAsync<HttpRequestException>(() => context.Http.GetAsync("https://example.com/", TestContext.Current.CancellationToken));
    }
}
