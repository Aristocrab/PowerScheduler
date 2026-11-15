using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Plugins.Dtos;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// Finds the plugin that provides a factor or an algorithm by its key.
/// </summary>
public static class PluginReferences
{
    public static async Task<IReadOnlyDictionary<string, PluginRefResponse>> ByFactorKeyAsync(
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var plugins = await db.Plugins.AsNoTracking().ToListAsync(cancellationToken);
        return Index(plugins.SelectMany(p => p.FactorKeys.Select(key => (key, plugin: p))));
    }

    public static async Task<IReadOnlyDictionary<string, PluginRefResponse>> BySolverKeyAsync(
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var plugins = await db.Plugins.AsNoTracking().ToListAsync(cancellationToken);
        return Index(plugins.SelectMany(p => p.SolverKeys.Select(key => (key, plugin: p))));
    }

    private static Dictionary<string, PluginRefResponse> Index(
        IEnumerable<(string Key, Domain.Entities.Plugin Plugin)> entries)
    {
        var result = new Dictionary<string, PluginRefResponse>(StringComparer.Ordinal);
        foreach (var (key, plugin) in entries)
        {
            result.TryAdd(key, new PluginRefResponse
            {
                Id = plugin.Id,
                Name = new LocalizedNameResponse { Uk = plugin.Name.Uk, En = plugin.Name.En },
                IsBuiltIn = plugin.IsBuiltIn,
                Enabled = plugin.Enabled
            });
        }

        return result;
    }
}
