using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Application.Features.Settings.Interfaces;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins.Services;

public sealed class PluginSettingsService : IPluginSettingsService
{
    private readonly AppDbContext _db;
    private readonly IPluginRegistry _registry;
    private readonly ISecretProtector _secrets;
    private readonly IScheduleGenerationService _generation;
    private readonly IMemoryCache _cache;
    private readonly IReadOnlyList<BuiltInPluginExtension> _builtIns;

    public PluginSettingsService(
        AppDbContext db,
        IPluginRegistry registry,
        ISecretProtector secrets,
        IScheduleGenerationService generation,
        IMemoryCache cache,
        IEnumerable<BuiltInPluginExtension> builtIns)
    {
        _db = db;
        _registry = registry;
        _secrets = secrets;
        _generation = generation;
        _cache = cache;
        _builtIns = [.. builtIns];
    }

    public async Task<IReadOnlyList<PluginSettingsSectionResponse>> GetSectionsAsync(CancellationToken cancellationToken)
    {
        var enabled = await _db.Plugins
            .AsNoTracking()
            .Where(p => p.Enabled && p.Loaded)
            .ToListAsync(cancellationToken);

        var sections = new List<PluginSettingsSectionResponse>();
        foreach (var plugin in enabled.OrderBy(p => p.Name.En, StringComparer.OrdinalIgnoreCase))
        {
            if (DeclarationOf(plugin) is { Fields.Count: > 0 } declaration)
            {
                sections.Add(await BuildSectionAsync(plugin, declaration, cancellationToken));
            }
        }

        return sections;
    }

    public async Task<PluginSettingsSectionResponse> UpdateAsync(
        Guid pluginId,
        UpdatePluginSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var plugin = await _db.Plugins.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pluginId, cancellationToken)
                     ?? throw new DomainException("The plugin was not found.");
        if (!plugin.Enabled || DeclarationOf(plugin) is not { } declaration)
        {
            throw new DomainException("This plugin has no settings to change.");
        }

        var fields = declaration.Fields.ToDictionary(field => field.Key, StringComparer.Ordinal);
        var unknown = request.Values.Keys.Where(key => !fields.ContainsKey(key)).ToList();
        if (unknown.Count > 0)
        {
            throw new DomainException($"The plugin has no settings named: {string.Join(", ", unknown)}.");
        }

        var stored = await _db.PluginSettingValues
            .Where(s => s.PluginId == pluginId)
            .ToDictionaryAsync(s => s.Key, StringComparer.Ordinal, cancellationToken);

        var problems = new List<string>();
        foreach (var (key, rawValue) in request.Values)
        {
            var field = fields[key];

            // A secret that was not sent stays as it is.
            if (field.Type == SettingFieldType.Secret && rawValue is null)
            {
                continue;
            }

            var value = rawValue?.Trim() ?? string.Empty;
            if (value.Length == 0)
            {
                if (field.Required && string.IsNullOrWhiteSpace(field.Default))
                {
                    problems.Add($"{key}: A value is required.");
                    continue;
                }

                if (stored.Remove(key, out var removed))
                {
                    _db.PluginSettingValues.Remove(removed);
                }

                continue;
            }

            if (PluginSettingsRules.CheckValue(field, value) is { } problem)
            {
                problems.Add($"{key}: {problem}");
                continue;
            }

            var isSecret = field.Type == SettingFieldType.Secret;
            var text = isSecret ? _secrets.Protect(value) : value;
            if (stored.TryGetValue(key, out var existing))
            {
                existing.Set(text, isSecret);
            }
            else
            {
                _db.PluginSettingValues.Add(PluginSettingValue.Create(pluginId, key, text, isSecret));
            }
        }

        if (problems.Count > 0)
        {
            throw new DomainException(string.Join(" ", problems));
        }

        await _db.SaveChangesAsync(cancellationToken);

        // What the plugin's widgets showed was built with the old values.
        foreach (var widget in WidgetsOf(plugin))
        {
            foreach (var language in PluginLanguages.All)
            {
                _cache.Remove(PluginWidgetsService.CacheKey(widget.Key, language));
            }
        }

        // Factors and solvers read the settings too, so schedules built with them are out of date.
        if (plugin.FactorKeys.Length > 0 || plugin.SolverKeys.Length > 0)
        {
            await _generation.RequestAutomaticAsync(null, cancellationToken);
        }

        var fresh = await _db.Plugins.AsNoTracking().FirstAsync(p => p.Id == pluginId, cancellationToken);
        return await BuildSectionAsync(fresh, declaration, cancellationToken);
    }

    public Task<PluginSettings> GetValuesAsync(LoadedPlugin plugin, CancellationToken cancellationToken) =>
        plugin.SettingsProvider is null
            ? Task.FromResult(PluginSettings.Empty)
            : ReadValuesAsync(plugin.SettingsProvider, plugin.FileName, cancellationToken);

    public Task<PluginSettings> GetValuesForBuiltInAsync(string pluginKey, CancellationToken cancellationToken)
    {
        var settings = _builtIns.FirstOrDefault(extension => extension.PluginKey == pluginKey)?.Settings;
        return settings is null
            ? Task.FromResult(PluginSettings.Empty)
            : ReadValuesAsync(settings, Plugin.BuiltInFilePrefix + pluginKey, cancellationToken);
    }

    public Task<PluginSettings> GetValuesForFactorAsync(string factorKey, CancellationToken cancellationToken)
    {
        var owner = _registry.Plugins.FirstOrDefault(p => p.Factors.Any(f => f.Key == factorKey));
        if (owner is not null)
        {
            return GetValuesAsync(owner, cancellationToken);
        }

        var builtIn = BuiltInPluginCatalog.All.FirstOrDefault(descriptor => descriptor.FactorKeys.Contains(factorKey));
        return builtIn is null ? Task.FromResult(PluginSettings.Empty) : GetValuesForBuiltInAsync(builtIn.Key, cancellationToken);
    }

    public Task<PluginSettings> GetValuesForSolverAsync(string solverKey, CancellationToken cancellationToken)
    {
        var owner = _registry.Plugins.FirstOrDefault(p => p.Solvers.Any(s => s.Key == solverKey));
        if (owner is not null)
        {
            return GetValuesAsync(owner, cancellationToken);
        }

        var builtIn = BuiltInPluginCatalog.All.FirstOrDefault(descriptor => descriptor.SolverKeys.Contains(solverKey));
        return builtIn is null ? Task.FromResult(PluginSettings.Empty) : GetValuesForBuiltInAsync(builtIn.Key, cancellationToken);
    }

    /// <summary>The declared defaults overlaid with what an administrator set for the plugin stored under <paramref name="fileName"/>.</summary>
    private async Task<PluginSettings> ReadValuesAsync(IPluginSettings declaration, string fileName, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in declaration.Fields)
        {
            if (field.Default is not null)
            {
                values[field.Key] = field.Default;
            }
        }

        var dbPluginId = await _db.Plugins
            .AsNoTracking()
            .Where(p => p.FileName == fileName)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (dbPluginId is null)
        {
            return new PluginSettings(values);
        }

        var declared = declaration.Fields.Select(field => field.Key).ToHashSet(StringComparer.Ordinal);
        var rows = await _db.PluginSettingValues
            .AsNoTracking()
            .Where(s => s.PluginId == dbPluginId)
            .ToListAsync(cancellationToken);
        foreach (var row in rows.Where(row => declared.Contains(row.Key)))
        {
            var text = row.IsSecret ? _secrets.Unprotect(row.Value) : row.Value;
            if (text is not null)
            {
                values[row.Key] = text;
            }
        }

        return new PluginSettings(values);
    }

    /// <summary>The settings the plugin declares: from its class when it is built in, from its DLL otherwise.</summary>
    private IPluginSettings? DeclarationOf(Plugin plugin) =>
        plugin.IsBuiltIn ? BuiltInOf(plugin)?.Settings : FindLoaded(plugin.FileName)?.SettingsProvider;

    private IReadOnlyList<IDashboardWidget> WidgetsOf(Plugin plugin) =>
        plugin.IsBuiltIn ? BuiltInOf(plugin)?.Widgets ?? [] : FindLoaded(plugin.FileName)?.Widgets ?? [];

    private BuiltInPluginExtension? BuiltInOf(Plugin plugin) =>
        _builtIns.FirstOrDefault(extension => plugin.FileName == Plugin.BuiltInFilePrefix + extension.PluginKey);

    private LoadedPlugin? FindLoaded(string fileName) =>
        _registry.Plugins.FirstOrDefault(p => string.Equals(p.FileName, fileName, StringComparison.OrdinalIgnoreCase));

    private async Task<PluginSettingsSectionResponse> BuildSectionAsync(
        Plugin plugin,
        IPluginSettings declaration,
        CancellationToken cancellationToken)
    {
        var rows = await _db.PluginSettingValues
            .AsNoTracking()
            .Where(s => s.PluginId == plugin.Id)
            .ToDictionaryAsync(s => s.Key, StringComparer.Ordinal, cancellationToken);

        return new PluginSettingsSectionResponse
        {
            PluginId = plugin.Id,
            PluginName = new LocalizedNameResponse { Uk = plugin.Name.Uk, En = plugin.Name.En },
            Fields = declaration.Fields.Select(field =>
            {
                rows.TryGetValue(field.Key, out var row);
                var isSecret = field.Type == SettingFieldType.Secret;
                return new PluginSettingFieldResponse
                {
                    Key = field.Key,
                    Label = ToName(field.DisplayNames),
                    Description = field.Descriptions is null ? null : ToName(field.Descriptions),
                    Type = field.Type.ToString().ToLowerInvariant(),
                    Required = field.Required,
                    Min = field.Min,
                    Max = field.Max,
                    Default = field.Default,
                    Options = field.Options
                        .Select(option => new PluginSettingOptionResponse { Value = option.Value, Label = ToName(option.DisplayNames) })
                        .ToList(),
                    Value = isSecret ? null : row?.Value,
                    HasValue = row is not null
                };
            }).ToList()
        };
    }

    private static LocalizedNameResponse ToName(IReadOnlyDictionary<string, string> names) => new()
    {
        Uk = names[PluginLanguages.Ukrainian],
        En = names[PluginLanguages.English]
    };
}
