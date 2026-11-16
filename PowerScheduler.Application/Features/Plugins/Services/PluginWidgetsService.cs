using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NodaTime;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Overview.Services;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Domain.Entities;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins.Services;

public sealed class PluginWidgetsService : IPluginWidgetsService
{
    public static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan ErrorCacheDuration = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan BuildTimeout = TimeSpan.FromSeconds(5);

    private const int MaxRows = 50;
    private const int MaxColumns = 10;
    private const int MaxBars = 30;
    private const int MaxItems = 30;
    private const int MaxTextLength = 2000;
    private const int MaxCellLength = 200;

    private readonly AppDbContext _db;
    private readonly IPluginRegistry _registry;
    private readonly IPluginSettingsService _settings;
    private readonly IOverviewService _overview;
    private readonly IHttpClientFactory _httpClients;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<PluginWidgetsService> _logger;
    private readonly IMemoryCache _cache;
    private readonly IClock _clock;
    private readonly IReadOnlyList<BuiltInPluginExtension> _builtIns;

    public PluginWidgetsService(
        AppDbContext db,
        IPluginRegistry registry,
        IPluginSettingsService settings,
        IOverviewService overview,
        IHttpClientFactory httpClients,
        ILoggerFactory loggerFactory,
        ILogger<PluginWidgetsService> logger,
        IMemoryCache cache,
        IClock clock,
        IEnumerable<BuiltInPluginExtension> builtIns)
    {
        _db = db;
        _registry = registry;
        _settings = settings;
        _overview = overview;
        _httpClients = httpClients;
        _loggerFactory = loggerFactory;
        _logger = logger;
        _cache = cache;
        _clock = clock;
        _builtIns = [.. builtIns];
    }

    public static string CacheKey(string widgetKey, string language) => $"widget:{widgetKey}:{language}";

    public async Task<IReadOnlyList<WidgetDescriptorResponse>> GetListAsync(CancellationToken cancellationToken)
    {
        var enabled = await EnabledPluginsAsync(cancellationToken);
        var result = new List<WidgetDescriptorResponse>();

        foreach (var owner in Owners())
        {
            if (!enabled.TryGetValue(owner.FileName, out var plugin))
            {
                continue;
            }

            foreach (var widget in owner.Widgets)
            {
                result.Add(new WidgetDescriptorResponse
                {
                    Key = widget.Key,
                    Title = Name(widget.DisplayNames),
                    Size = widget.Size == WidgetSize.Full ? "full" : "half",
                    PluginId = plugin.Id,
                    PluginName = new LocalizedNameResponse { Uk = plugin.Name.Uk, En = plugin.Name.En }
                });
            }
        }

        return result;
    }

    public async Task<WidgetDataResponse?> GetDataAsync(string key, string language, CancellationToken cancellationToken)
    {
        language = string.Equals(language, PluginLanguages.English, StringComparison.OrdinalIgnoreCase)
            ? PluginLanguages.English
            : PluginLanguages.Ukrainian;

        var owner = Owners().FirstOrDefault(candidate => candidate.Widgets.Any(widget => widget.Key == key));
        if (owner is null)
        {
            return null;
        }

        var enabled = await EnabledPluginsAsync(cancellationToken);
        if (!enabled.ContainsKey(owner.FileName))
        {
            return null;
        }

        var widget = owner.Widgets.First(candidate => candidate.Key == key);
        var cacheKey = CacheKey(key, language);
        if (_cache.TryGetValue(cacheKey, out WidgetDataResponse? cached) && cached is not null)
        {
            return cached;
        }

        var response = await BuildAsync(owner, widget, language, cancellationToken);
        _cache.Set(cacheKey, response, response.Status == "ok" ? CacheDuration : ErrorCacheDuration);
        return response;
    }

    /// <summary>A plugin that has widgets: a loaded DLL or a built-in plugin.</summary>
    private sealed class WidgetOwner
    {
        public WidgetOwner(string fileName, IReadOnlyList<IDashboardWidget> widgets, LoadedPlugin? loaded, string? builtInKey)
        {
            FileName = fileName;
            Widgets = widgets;
            Loaded = loaded;
            BuiltInKey = builtInKey;
        }

        public string FileName { get; }

        public IReadOnlyList<IDashboardWidget> Widgets { get; }

        public LoadedPlugin? Loaded { get; }

        public string? BuiltInKey { get; }
    }

    private IEnumerable<WidgetOwner> Owners() =>
        _registry.Plugins
            .Where(plugin => plugin.Widgets.Count > 0)
            .Select(plugin => new WidgetOwner(plugin.FileName, plugin.Widgets, plugin, null))
            .Concat(_builtIns
                .Where(extension => extension.Widgets.Count > 0)
                .Select(extension => new WidgetOwner(Plugin.BuiltInFilePrefix + extension.PluginKey, extension.Widgets, null, extension.PluginKey)));

    private async Task<WidgetDataResponse> BuildAsync(
        WidgetOwner owner,
        IDashboardWidget widget,
        string language,
        CancellationToken cancellationToken)
    {
        try
        {
            var context = new WidgetContext
            {
                Language = language,
                Now = _clock.GetCurrentInstant(),
                Regions = await SnapshotAsync(cancellationToken),
                Settings = owner.Loaded is not null
                    ? await _settings.GetValuesAsync(owner.Loaded, cancellationToken)
                    : await _settings.GetValuesForBuiltInAsync(owner.BuiltInKey ?? string.Empty, cancellationToken),
                Logger = _loggerFactory.CreateLogger($"Plugin.{widget.Key}"),
                Http = _httpClients.CreateClient(PluginHttp.ClientName)
            };

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(BuildTimeout);

            // A widget that ignores the cancellation token must not hold the page up either.
            var build = widget.BuildAsync(context, timeout.Token);
            var finished = await Task.WhenAny(build, Task.Delay(BuildTimeout, cancellationToken));
            if (finished != build)
            {
                timeout.Cancel();
                _ = build.ContinueWith(static task => _ = task.Exception, TaskContinuationOptions.OnlyOnFaulted);
                _logger.LogWarning("Widget {WidgetKey} took longer than {Seconds} s and was cut off", widget.Key, BuildTimeout.TotalSeconds);
                return Failed(widget.Key);
            }

            var content = await build;
            return new WidgetDataResponse { Key = widget.Key, Status = "ok", Content = ToResponse(content) };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Widget {WidgetKey} failed", widget.Key);
            return Failed(widget.Key);
        }
    }

    private static WidgetDataResponse Failed(string key) => new() { Key = key, Status = "error" };

    private async Task<Dictionary<string, Plugin>> EnabledPluginsAsync(CancellationToken cancellationToken) =>
        (await _db.Plugins.AsNoTracking().Where(p => p.Enabled && p.Loaded).ToListAsync(cancellationToken))
        .ToDictionary(p => p.FileName, StringComparer.OrdinalIgnoreCase);

    /// <summary>One snapshot is shared by all widgets for a few seconds, however many are on the dashboard.</summary>
    private async Task<IReadOnlyList<RegionSnapshot>> SnapshotAsync(CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue("widget-snapshot", out IReadOnlyList<RegionSnapshot>? cached) && cached is not null)
        {
            return cached;
        }

        var map = await _overview.GetMapAsync(1, 100, cancellationToken);
        var snapshot = map.Items.Select(region =>
        {
            var queues = region.Sectors.SelectMany(sector => sector.Queues).OrderBy(queue => queue.Number).ToList();
            return new RegionSnapshot
            {
                Code = region.Code,
                Name = region.Name,
                NameEnglish = RegionEnglishNames.For(region.Code, region.Name),
                QueueCount = queues.Count,
                QueuesWithoutPowerNow = region.QueuesWithoutPowerNow,
                OutageLoadMw = queues.Where(queue => queue.IsOutageNow).Sum(queue => queue.LoadMw),
                Queues = queues.Select(queue => new QueueSnapshot
                {
                    Number = queue.Number,
                    Name = queue.Name,
                    LoadMw = queue.LoadMw,
                    IsOutageNow = queue.IsOutageNow,
                    CurrentOutageEndsAt = queue.CurrentOutageEndsAt,
                    NextOutageStartsAt = queue.NextOutageStartsAt
                }).ToList()
            };
        }).ToList();

        _cache.Set("widget-snapshot", (IReadOnlyList<RegionSnapshot>)snapshot, TimeSpan.FromSeconds(20));
        return snapshot;
    }

    /// <summary>
    /// Turns what the plugin returned into the response, enforcing the size limits so that a plugin cannot
    /// flood the page. Anything that does not fit the shape is an error (the widget is then shown as unavailable).
    /// </summary>
    public static WidgetContentResponse ToResponse(WidgetContent? content)
    {
        switch (content)
        {
            case StatWidgetContent stat:
                return new WidgetContentResponse
                {
                    Kind = "stat",
                    Label = Clip(stat.Label, MaxCellLength),
                    Value = Clip(stat.Value, MaxCellLength),
                    Hint = stat.Hint is null ? null : Clip(stat.Hint, MaxCellLength),
                    Tone = stat.Tone.ToString().ToLowerInvariant()
                };

            case TableWidgetContent table:
                if (table.Columns is null || table.Rows is null || table.Columns.Count is 0 or > MaxColumns)
                {
                    throw new InvalidOperationException("A table needs 1 to 10 columns and a list of rows.");
                }

                if (table.Rows.Count > MaxRows || table.Rows.Any(row => row is null || row.Count != table.Columns.Count))
                {
                    throw new InvalidOperationException("A table has at most 50 rows and each row needs a cell per column.");
                }

                return new WidgetContentResponse
                {
                    Kind = "table",
                    Columns = table.Columns.Select(column => Clip(column, MaxCellLength)).ToList(),
                    Rows = table.Rows.Select(row => (IReadOnlyList<string>)row.Select(cell => Clip(cell, MaxCellLength)).ToList()).ToList()
                };

            case BarChartWidgetContent bars:
                if (bars.Bars is null || bars.Bars.Count > MaxBars || bars.Bars.Any(bar => !double.IsFinite(bar.Value)))
                {
                    throw new InvalidOperationException("A bar chart has at most 30 bars and every value must be a number.");
                }

                return new WidgetContentResponse
                {
                    Kind = "bars",
                    Bars = bars.Bars.Select(bar => new WidgetBarResponse { Label = Clip(bar.Label, MaxCellLength), Value = bar.Value }).ToList(),
                    Unit = bars.Unit is null ? null : Clip(bars.Unit, 20)
                };

            case TextWidgetContent text:
                if (text.Items is null || text.Items.Count > MaxItems)
                {
                    throw new InvalidOperationException("A text widget has at most 30 list items.");
                }

                return new WidgetContentResponse
                {
                    Kind = "text",
                    Text = text.Text is null ? null : Clip(text.Text, MaxTextLength),
                    Items = text.Items.Select(item => Clip(item, MaxCellLength)).ToList()
                };

            default:
                throw new InvalidOperationException("The widget returned no content, or a kind of content that does not exist.");
        }
    }

    private static string Clip(string? value, int maxLength)
    {
        value ??= string.Empty;
        return value.Length > maxLength ? value[..maxLength] : value;
    }

    private static LocalizedNameResponse Name(IReadOnlyDictionary<string, string> names) => new()
    {
        Uk = names[PluginLanguages.Ukrainian],
        En = names[PluginLanguages.English]
    };
}
