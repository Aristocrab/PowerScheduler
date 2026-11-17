using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Application.Features.Settings;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Plugins.Services;

public sealed class PluginsService : IPluginsService
{
    private readonly AppDbContext _db;
    private readonly IPluginRegistry _registry;
    private readonly IScheduleGenerationService _generation;
    private readonly ILogger<PluginsService> _logger;
    private readonly IOptions<PluginOptions> _options;

    public PluginsService(
        AppDbContext db,
        IPluginRegistry registry,
        IScheduleGenerationService generation,
        ILogger<PluginsService> logger,
        IOptions<PluginOptions> options)
    {
        _db = db;
        _registry = registry;
        _generation = generation;
        _logger = logger;
        _options = options;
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
            Items = plugins.Select(ToResponse).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<PluginResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var plugin = await _db.Plugins.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return plugin is null ? null : ToResponse(plugin);
    }

    public async Task<PluginDownloadResponse?> GetDownloadAsync(Guid id, CancellationToken cancellationToken)
    {
        var plugin = await _db.Plugins.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (plugin is null || plugin.IsBuiltIn ||
            !PluginFileRules.TryNormalizeFileName(plugin.FileName, out var fileName, out _))
        {
            return null;
        }

        var path = Path.Combine(_options.Value.Folder, fileName);
        if (!File.Exists(path))
        {
            return null;
        }

        return new PluginDownloadResponse
        {
            FileName = fileName,
            Content = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
        };
    }

    public async Task<PluginDeleteOutcome> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var plugin = await _db.Plugins.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (plugin is null)
        {
            return PluginDeleteOutcome.NotFound;
        }

        if (plugin.IsBuiltIn)
        {
            return PluginDeleteOutcome.BuiltIn;
        }

        var settings = await _db.GetSettingsAsync(cancellationToken);
        if (plugin.SolverKeys.Contains(settings.ActiveSolverKey, StringComparer.Ordinal))
        {
            return PluginDeleteOutcome.ActiveAlgorithm;
        }

        if (!PluginFileRules.TryNormalizeFileName(plugin.FileName, out var fileName, out _))
        {
            return PluginDeleteOutcome.FileInUse;
        }

        var path = Path.Combine(_options.Value.Folder, fileName);
        var stagedPath = Path.Combine(_options.Value.Folder, $".delete-{Guid.NewGuid():N}.tmp");
        var fileStaged = false;
        if (File.Exists(path))
        {
            try
            {
                File.Move(path, stagedPath);
                fileStaged = true;
            }
            catch (IOException)
            {
                return PluginDeleteOutcome.FileInUse;
            }
            catch (UnauthorizedAccessException)
            {
                return PluginDeleteOutcome.FileInUse;
            }
        }

        try
        {
            var factors = await _db.Factors
                .Where(factor => plugin.FactorKeys.Contains(factor.Key))
                .ToListAsync(cancellationToken);
            _db.Factors.RemoveRange(factors);
            _db.Plugins.Remove(plugin);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (fileStaged && File.Exists(stagedPath))
            {
                File.Move(stagedPath, path);
            }

            throw;
        }

        var unregistered = _registry.Unregister(fileName);
        _logger.LogInformation("Plugin {FileName} deleted; removed from the registry: {Unregistered}", fileName, unregistered);
        if (fileStaged)
        {
            try
            {
                File.Delete(stagedPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "Deleted plugin {FileName} from the registry but could not remove its staged file", fileName);
            }
        }

        await _generation.RequestAutomaticAsync(null, cancellationToken);
        return PluginDeleteOutcome.Deleted;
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
        return ToResponse(plugin);
    }

    private PluginResponse ToResponse(Plugin plugin)
    {
        var response = plugin.Adapt<PluginResponse>();
        response.WidgetCount = _registry.Plugins.FirstOrDefault(loaded => loaded.FileName == plugin.FileName)?.Widgets.Count ?? 0;
        return response;
    }

    public async Task EnsureBuiltInPluginsAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.Plugins.Where(p => p.IsBuiltIn).ToListAsync(cancellationToken);

        foreach (var builtIn in _registry.Plugins.Where(plugin => plugin.IsBuiltIn))
        {
            var factorKeys = builtIn.Factors.Select(factor => factor.Key).ToList();
            var solverKeys = builtIn.Solvers.Select(solver => solver.Key).ToList();
            var plugin = existing.FirstOrDefault(p => p.FileName == builtIn.FileName);
            if (plugin is null)
            {
                _db.Plugins.Add(Plugin.CreateBuiltIn(
                    builtIn.FileName[Plugin.BuiltInFilePrefix.Length..],
                    builtIn.Name,
                    builtIn.Version,
                    factorKeys,
                    solverKeys));
            }
            else
            {
                plugin.Refresh(builtIn.Name, builtIn.Version, factorKeys, solverKeys);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> SyncLoadedPluginsAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.Plugins.Where(p => !p.IsBuiltIn).ToListAsync(cancellationToken);
        var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var loadedCount = 0;

        foreach (var loaded in _registry.Plugins.Where(plugin => !plugin.IsBuiltIn))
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
