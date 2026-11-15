using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Plugins.Services;

public sealed class PluginsService : IPluginsService
{
    private readonly AppDbContext _db;
    private readonly IPluginRegistry _registry;
    private readonly IScheduleGenerationService _generation;
    private readonly ILogger<PluginsService> _logger;

    public PluginsService(
        AppDbContext db,
        IPluginRegistry registry,
        IScheduleGenerationService generation,
        ILogger<PluginsService> logger)
    {
        _db = db;
        _registry = registry;
        _generation = generation;
        _logger = logger;
    }

    public async Task<PagedResult<PluginResponse>> GetListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = PagingRules.ClampPage(page);
        pageSize = PagingRules.ClampPageSize(pageSize);

        var total = await _db.Plugins.CountAsync(cancellationToken);
        var plugins = await _db.Plugins
            .AsNoTracking()
            .OrderBy(p => p.Name.En)
            .ThenBy(p => p.FileName)
            .Skip(PagingRules.Skip(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PluginResponse>
        {
            Items = plugins.Select(p => p.Adapt<PluginResponse>()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<PluginResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var plugin = await _db.Plugins.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return plugin?.Adapt<PluginResponse>();
    }

    public async Task<PluginResponse?> SetEnabledAsync(Guid id, bool enabled, CancellationToken cancellationToken)
    {
        var plugin = await _db.Plugins.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (plugin is null)
        {
            return null;
        }

        if (enabled)
        {
            plugin.Enable();
        }
        else
        {
            plugin.Disable();
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Switching a plugin on or off changes which factors and algorithms take part, so rebuild at once.
        await _generation.RequestAutomaticAsync(null, cancellationToken);
        return plugin.Adapt<PluginResponse>();
    }

    public async Task EnsureBuiltInPluginsAsync(CancellationToken cancellationToken)
    {
        var version = typeof(ApplicationAssemblyMarker).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
        var existing = await _db.Plugins.Where(p => p.IsBuiltIn).ToListAsync(cancellationToken);

        foreach (var descriptor in BuiltInPluginCatalog.All)
        {
            var plugin = existing.FirstOrDefault(p => p.FileName == Plugin.BuiltInFilePrefix + descriptor.Key);
            if (plugin is null)
            {
                _db.Plugins.Add(Plugin.CreateBuiltIn(
                    descriptor.Key,
                    descriptor.Name,
                    version,
                    descriptor.FactorKeys,
                    descriptor.SolverKeys));
            }
            else
            {
                plugin.Refresh(descriptor.Name, version, descriptor.FactorKeys, descriptor.SolverKeys);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> SyncLoadedPluginsAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.Plugins.Where(p => !p.IsBuiltIn).ToListAsync(cancellationToken);
        var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var loadedCount = 0;

        foreach (var loaded in _registry.Plugins)
        {
            seenFiles.Add(loaded.FileName);

            var plugin = existing.FirstOrDefault(
                p => string.Equals(p.FileName, loaded.FileName, StringComparison.OrdinalIgnoreCase));

            foreach (var warning in loaded.Warnings)
            {
                _logger.LogWarning("Plugin {FileName}: {Warning}", loaded.FileName, warning);
            }

            if (loaded.Error is not null)
            {
                _logger.LogError("Plugin {FileName} failed to load: {Error}", loaded.FileName, loaded.Error);

                if (plugin is null)
                {
                    plugin = Plugin.Create(loaded.FileName, loaded.Name, loaded.Version, [], []);
                    _db.Plugins.Add(plugin);
                }

                plugin.MarkFailed(loaded.Error);
                continue;
            }

            var factorKeys = loaded.Factors.Select(f => f.Key).ToList();
            var solverKeys = loaded.Solvers.Select(s => s.Key).ToList();

            if (plugin is null)
            {
                _db.Plugins.Add(Plugin.Create(loaded.FileName, loaded.Name, loaded.Version, factorKeys, solverKeys));
            }
            else
            {
                plugin.Refresh(loaded.Name, loaded.Version, factorKeys, solverKeys);
            }

            loadedCount++;
        }

        foreach (var plugin in existing.Where(p => !p.IsBuiltIn && !seenFiles.Contains(p.FileName)))
        {
            plugin.MarkMissing();
        }

        await _db.SaveChangesAsync(cancellationToken);
        return loadedCount;
    }
}
