using FluentValidation;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using PowerScheduler.Application;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations;
using PowerScheduler.Application.Features.Algorithms.Services;
using PowerScheduler.Application.Features.Capacity.Dtos;
using PowerScheduler.Application.Features.Capacity.Services;
using PowerScheduler.Application.Features.Calculations.Interfaces;
using PowerScheduler.Application.Features.Calculations.Services;
using PowerScheduler.Application.Features.Factors;
using PowerScheduler.Application.Features.Factors.Interfaces;
using PowerScheduler.Application.Features.Factors.Services;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Application.Features.Overview.Services;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Application.Features.Chat.Interfaces;
using PowerScheduler.Application.Features.Chat.Services;
using PowerScheduler.Application.Features.Settings;
using PowerScheduler.Application.Features.Settings.Interfaces;
using PowerScheduler.Application.Features.Settings.Services;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Api;

/// <summary>
/// Mirrors the registrations in Program.cs so wiring mistakes (missing or mis-scoped dependencies) fail in tests
/// instead of at startup.
/// </summary>
public sealed class CompositionTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddOptions();
        services.AddSingleton<IClock>(SystemClock.Instance);
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql("Host=localhost;Database=unused", npgsql => npgsql.UseNodaTime()));

        services.Configure<WeatherOptions>(_ => { });
        services.AddHttpClient<IWeatherProvider, OpenMeteoWeatherProvider>();
        services.AddDataProtection();
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        services.AddSingleton<IChatClientFactory, OpenAiChatClientFactory>();
        services.AddScoped<ChatToolsFactory>();
        services.AddBuiltInFactors();
        services.AddBuiltInSolvers();
        services.AddPlugins(Path.Combine(Path.GetTempPath(), "powerscheduler-no-plugins-" + Guid.NewGuid().ToString("N")));
        services.AddSingleton<ICalculationQueue, ChannelCalculationQueue>();

        services.AddValidatorsFromAssemblyContaining<ApplicationAssemblyMarker>();
        services.Scan(scan => scan
            .FromAssemblyOf<ApplicationAssemblyMarker>()
            .AddClasses(classes => classes.Where(type => type.Name.EndsWith("Service", StringComparison.Ordinal)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    [Fact]
    public void FeatureServices_ResolveInsideAScope()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var resolver = scope.ServiceProvider;

        resolver.GetRequiredService<ICalculationsService>().ShouldBeOfType<CalculationsService>();
        resolver.GetRequiredService<ICalculationExecutionService>().ShouldBeOfType<CalculationExecutionService>();
        resolver.GetRequiredService<IPluginsService>().ShouldBeOfType<PluginsService>();
        resolver.GetRequiredService<IPluginAvailabilityService>().ShouldBeOfType<PluginAvailabilityService>();
        resolver.GetRequiredService<IOverviewService>().ShouldBeOfType<OverviewService>();
        resolver.GetRequiredService<IFactorsService>().ShouldBeOfType<FactorsService>();
        resolver.GetRequiredService<IPluginRegistry>().Plugins.ShouldAllBe(plugin => plugin.IsBuiltIn);
        resolver.GetRequiredService<IScheduleGenerationService>().ShouldBeOfType<ScheduleGenerationService>();
        resolver.GetRequiredService<IAlgorithmsService>().ShouldNotBeNull();
        resolver.GetRequiredService<ICapacityService>().ShouldBeOfType<CapacityService>();
        resolver.GetRequiredService<ISettingsService>().ShouldBeOfType<SettingsService>();
        resolver.GetRequiredService<IPluginSettingsService>().ShouldBeOfType<PluginSettingsService>();
        resolver.GetRequiredService<IPluginWidgetsService>().ShouldBeOfType<PluginWidgetsService>();
        resolver.GetRequiredService<IValidator<UpdateRegionCapacityRequest>>().ShouldNotBeNull();
    }

    [Fact]
    public void BuiltIns_AreRegisteredAsKeyedServices()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var resolver = scope.ServiceProvider;

        foreach (var key in new[] { "weather", "public-holidays", "day-type", "night-hours" })
        {
            resolver.GetRequiredKeyedService<IScheduleFactor>(key).Key.ShouldBe(key);
        }

        foreach (var key in new[] { "round-robin-fairness", "weighted-greedy" })
        {
            resolver.GetRequiredKeyedService<IScheduleSolver>(key).Key.ShouldBe(key);
        }

        resolver.GetServices<IScheduleFactor>().Count().ShouldBe(4);
        resolver.GetServices<IScheduleSolver>().Count().ShouldBe(2);
    }

    [Fact]
    public void Queue_IsASingletonSharedBetweenScopes()
    {
        using var provider = BuildProvider();

        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        first.ServiceProvider.GetRequiredService<ICalculationQueue>()
            .ShouldBeSameAs(second.ServiceProvider.GetRequiredService<ICalculationQueue>());
    }
}
