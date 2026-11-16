using Microsoft.Extensions.DependencyInjection;
using PowerScheduler.Application.Features.Factors.BuiltIn;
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

        services.AddSingleton<TFactor>();
        services.AddSingleton<IScheduleFactor>(provider => provider.GetRequiredService<TFactor>());
        services.AddKeyedSingleton<IScheduleFactor>(key, (provider, _) => provider.GetRequiredService<TFactor>());
        return services;
    }

    public static IServiceCollection AddBuiltInFactors(this IServiceCollection services)
    {
        return services
            .AddScheduleFactor<WeatherFactor>(WeatherFactor.FactorKey)
            .AddScheduleFactor<PublicHolidaysFactor>(PublicHolidaysFactor.FactorKey)
            .AddScheduleFactor<DayTypeFactor>(DayTypeFactor.FactorKey)
            .AddScheduleFactor<NightHoursFactor>(NightHoursFactor.FactorKey);
    }
}
