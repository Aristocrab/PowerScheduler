using Microsoft.Extensions.DependencyInjection;
using PowerScheduler.Application.Features.Calculations.Solvers;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Calculations;

public static class SolverServiceCollectionExtensions
{
    public static IServiceCollection AddScheduleSolver<TSolver>(this IServiceCollection services, string key)
        where TSolver : class, IScheduleSolver
    {
        if (!PluginKey.IsValid(key))
        {
            throw new ArgumentException("Solver key must be lowercase kebab-case.", nameof(key));
        }

        services.AddSingleton<TSolver>();
        services.AddSingleton<IScheduleSolver>(provider => provider.GetRequiredService<TSolver>());
        services.AddKeyedSingleton<IScheduleSolver>(key, (provider, _) => provider.GetRequiredService<TSolver>());
        return services;
    }

    public static IServiceCollection AddBuiltInSolvers(this IServiceCollection services)
    {
        return services
            .AddScheduleSolver<RoundRobinFairnessSolver>(RoundRobinFairnessSolver.SolverKey)
            .AddScheduleSolver<WeightedGreedySolver>(WeightedGreedySolver.SolverKey);
    }
}
