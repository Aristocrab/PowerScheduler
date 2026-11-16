using Microsoft.Extensions.DependencyInjection;
using PowerScheduler.Application.Features.Factors.BuiltIn;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Factors;

public static class FactorServiceCollectionExtensions
{
    public static IServiceCollection AddScheduleFactor<TFactor>(this IServiceCollection services, string key)
        where TFactor : class, IScheduleFactor
    {
        if (!PluginKey.IsValid(key))
        {
            throw new ArgumentException("Factor key must be lowercase kebab-case.", nameof(key));
        }

        services.AddScoped<TFactor>();
        services.AddScoped<IScheduleFactor>(provider => provider.GetRequiredService<TFactor>());
        services.AddKeyedScoped<IScheduleFactor>(key, (provider, _) => provider.GetRequiredService<TFactor>());
        return services;
    }

    public static IServiceCollection AddBuiltInFactors(this IServiceCollection services)
    {
        // The settings and the widget of the built-in plugins go with them, matched by the plugin key.
        services.AddSingleton(new BuiltInPluginExtension(NightHoursFactor.FactorKey, new NightHoursSettings(), []));
        services.AddSingleton(provider => new BuiltInPluginExtension(
            WeatherFactor.FactorKey,
            new WeatherSettings(),
            [new WeatherWidget(provider.GetRequiredService<IServiceScopeFactory>())]));

        return services
            .AddScheduleFactor<WeatherFactor>(WeatherFactor.FactorKey)
            .AddScheduleFactor<PublicHolidaysFactor>(PublicHolidaysFactor.FactorKey)
            .AddScheduleFactor<DayTypeFactor>(DayTypeFactor.FactorKey)
            .AddScheduleFactor<NightHoursFactor>(NightHoursFactor.FactorKey);
    }
}
