using System.ComponentModel;
using PowerScheduler.Application.Features.PluginAuthoring.Services;
using PowerScheduler.Application.Features.PluginAuthoring.Dtos;
using PowerScheduler.Application.Features.PluginAuthoring;
using FluentValidation;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NodaTime;
using NodaTime.Text;
using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Algorithms.Dtos;
using PowerScheduler.Application.Features.Algorithms.Services;
using PowerScheduler.Application.Features.Calculations.Services;
using PowerScheduler.Application.Features.Capacity.Dtos;
using PowerScheduler.Application.Features.Capacity.Services;
using PowerScheduler.Application.Features.ConsumerQueues.Dtos;
using PowerScheduler.Application.Features.ConsumerQueues.Services;
using PowerScheduler.Application.Features.Factors.Dtos;
using PowerScheduler.Application.Features.Factors.Services;
using PowerScheduler.Application.Features.GridSectors.Dtos;
using PowerScheduler.Application.Features.GridSectors.Services;
using PowerScheduler.Application.Features.Overview.Dtos;
using PowerScheduler.Application.Features.Overview.Services;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Application.Features.Regions.Dtos;
using PowerScheduler.Application.Features.Regions.Services;
using PowerScheduler.Application.Features.Schedules.Services;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Application.Features.Settings.Services;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;

namespace PowerScheduler.Application.Features.Chat.Services;

/// <summary>
/// Builds the tools the assistant may call for one request. The tool set depends on the role of the caller
/// (see <see cref="ChatToolCatalog"/>); every change is wrapped so it runs only after the user confirmed it.
/// Registered explicitly in <c>Program.cs</c> (its name does not end in "Service").
/// </summary>
public sealed class ChatToolsFactory
{
    private const string TimeZoneId = "Europe/Kyiv";
    private const int PageSize = 100;

    private readonly IOverviewService _overview;
    private readonly IRegionsService _regions;
    private readonly ISchedulesService _schedules;
    private readonly ICapacityService _capacity;
    private readonly IFactorsService _factors;
    private readonly IAlgorithmsService _algorithms;
    private readonly IPluginsService _plugins;
    private readonly ICalculationsService _calculations;
    private readonly ISettingsService _settings;
    private readonly IGridSectorsService _sectors;
    private readonly IConsumerQueuesService _queues;
    private readonly IPluginAuthoringService _authoring;
    private readonly IServiceProvider _services;
    private readonly IClock _clock;
    private readonly ILogger<ChatToolsFactory> _logger;

    public ChatToolsFactory(
        IOverviewService overview,
        IRegionsService regions,
        ISchedulesService schedules,
        ICapacityService capacity,
        IFactorsService factors,
        IAlgorithmsService algorithms,
        IPluginsService plugins,
        ICalculationsService calculations,
        ISettingsService settings,
        IGridSectorsService sectors,
        IConsumerQueuesService queues,
        IPluginAuthoringService authoring,
        IServiceProvider services,
        IClock clock,
        ILogger<ChatToolsFactory> logger)
    {
        _overview = overview;
        _regions = regions;
        _schedules = schedules;
        _capacity = capacity;
        _factors = factors;
        _algorithms = algorithms;
        _plugins = plugins;
        _calculations = calculations;
        _settings = settings;
        _sectors = sectors;
        _queues = queues;
        _authoring = authoring;
        _services = services;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>
    /// The tools for a role; <paramref name="role"/> is null for an anonymous visitor.
    /// </summary>
    public IReadOnlyList<AITool> Create(UserRole? role, string? userName)
    {
        var allowed = ChatToolCatalog.NamesFor(role);
        var auditUser = $"{userName ?? "unknown"} ({role})";
        var tools = new List<AITool>();

        foreach (var (name, description, method) in Definitions())
        {
            if (!allowed.Contains(name))
            {
                continue;
            }

            var isWrite = ChatToolCatalog.IsWrite(name);
            AIFunction function = new GuardedAIFunction(
                AIFunctionFactory.Create(method, name, description),
                _logger,
                isWrite ? auditUser : null);
            tools.Add(isWrite ? new ApprovalRequiredAIFunction(function) : function);
        }

        return tools;
    }

    private IEnumerable<(string Name, string Description, Delegate Method)> Definitions()
    {
        yield return ("get_overview", "Overall picture: how many queues are without power now, regions, queues, enabled factors.", GetOverviewAsync);
        yield return ("list_regions_with_outages", "The regions where some queues are without power right now, with the outage load.", ListRegionsWithOutagesAsync);
        yield return ("get_region_status", "The current state of one region: sectors and queues, who is without power now and when it changes.", GetRegionStatusAsync);
        yield return ("get_upcoming_changes", "The nearest moments when power goes off or comes back, for all regions or one region.", GetUpcomingChangesAsync);
        yield return ("get_region_schedule", "The planned outages of one region for one day, per queue. Times are Kyiv time.", GetRegionScheduleAsync);

        yield return ("get_capacity", "The capacity, total queue load and deficit of every region (MW).", GetCapacityAsync);
        yield return ("get_factors", "The factors with their weights and whether they are enabled.", GetFactorsAsync);
        yield return ("get_algorithms", "The scheduling algorithms and which one is active.", GetAlgorithmsAsync);
        yield return ("get_plugins", "The plugins (built-in and external) and whether they are enabled.", GetPluginsAsync);
        yield return ("get_calculations", "The latest schedule calculations (generation runs), optionally of one region.", GetCalculationsAsync);
        yield return ("get_settings", "The generation settings (time, horizon, slot length, automatic generation, critical cuts).", GetSettingsAsync);

        yield return ("set_region_capacity", "Set the capacity of a region in MW; null clears it (no schedule is generated without capacity).", SetRegionCapacityAsync);
        yield return ("set_factor_weight", "Change the weight (0..1) and the enabled flag of a factor.", SetFactorWeightAsync);
        yield return ("select_algorithm", "Make an algorithm the active one.", SelectAlgorithmAsync);
        yield return ("generate_schedules", "Start schedule generation for all regions now (the same as the daily run).", GenerateSchedulesAsync);
        yield return ("update_generation_settings", "Change generation settings; omitted values stay as they are.", UpdateGenerationSettingsAsync);

        yield return ("get_plugin_authoring_guide", "How to write a plugin: a factor, an algorithm, a dashboard widget and/or plugin settings. The contract, the rules and examples. Read it before writing a plugin.", GetPluginAuthoringGuide);
        yield return ("check_plugin_code", "Compile and analyse plugin code without running it; returns the errors to fix.", CheckPluginCodeAsync);
        yield return ("create_plugin", "Create a plugin from C# code. The admin confirms the code; the plugin is created switched off.", CreatePluginAsync);

        yield return ("set_plugin_enabled", "Enable or disable a plugin.", SetPluginEnabledAsync);
        yield return ("add_grid_sector", "Add a grid sector to a region.", AddGridSectorAsync);
        yield return ("update_grid_sector", "Rename a grid sector or change its capacity.", UpdateGridSectorAsync);
        yield return ("delete_grid_sector", "Delete a grid sector (only when it has no queues).", DeleteGridSectorAsync);
        yield return ("add_consumer_queue", "Add a consumer queue to a grid sector.", AddConsumerQueueAsync);
        yield return ("update_consumer_queue", "Change the name, priority or load of a consumer queue.", UpdateConsumerQueueAsync);
        yield return ("delete_consumer_queue", "Delete a consumer queue.", DeleteConsumerQueueAsync);
    }

    // ---- public read

    private async Task<object> GetOverviewAsync(CancellationToken cancellationToken)
    {
        var overview = await _overview.GetOverviewAsync(cancellationToken);
        return new
        {
            regions = overview.RegionCount,
            gridSectors = overview.GridSectorCount,
            consumerQueues = overview.ConsumerQueueCount,
            queuesWithoutPowerNow = overview.QueuesWithoutPowerNow,
            enabledFactors = overview.EnabledFactorCount,
            availableAlgorithms = overview.AvailableSolverCount,
            asOf = Local(overview.GeneratedAt)
        };
    }

    private async Task<object> ListRegionsWithOutagesAsync(CancellationToken cancellationToken)
    {
        var regions = await LoadMapAsync(cancellationToken);
        return regions
            .Where(region => region.QueuesWithoutPowerNow > 0)
            .Select(region => new
            {
                region = region.Name,
                queuesWithoutPower = region.QueuesWithoutPowerNow,
                totalQueues = region.Sectors.Sum(sector => sector.Queues.Count),
                outageLoadMw = region.Sectors.Sum(sector => sector.OutageLoadMw)
            })
            .OrderByDescending(item => item.outageLoadMw)
            .ToList();
    }

    private async Task<object> GetRegionStatusAsync(
        [Description("The region name, for example 'Київська' or 'Lviv', or its code like UA-46.")] string region,
        CancellationToken cancellationToken)
    {
        var found = await FindRegionAsync(region, cancellationToken);
        return new
        {
            region = found.Name,
            code = found.Code,
            queuesWithoutPower = found.QueuesWithoutPowerNow,
            sectors = found.Sectors.Select(sector => new
            {
                id = sector.Id,
                name = sector.Name,
                capacityMw = sector.CapacityMw,
                outageLoadMw = sector.OutageLoadMw,
                queues = sector.Queues.Select(queue => new
                {
                    id = queue.QueueId,
                    number = queue.Number,
                    name = queue.Name,
                    priority = queue.Priority.ToString(),
                    loadMw = queue.LoadMw,
                    withoutPowerNow = queue.IsOutageNow,
                    powerReturnsAt = Local(queue.CurrentOutageEndsAt),
                    nextOutageAt = Local(queue.NextOutageStartsAt)
                })
            })
        };
    }

    private async Task<object> GetUpcomingChangesAsync(
        [Description("A region name or code; leave empty for all regions.")] string? region,
        [Description("How many changes to return (1-30, default 15).")] int? limit,
        CancellationToken cancellationToken)
    {
        var regions = string.IsNullOrWhiteSpace(region)
            ? await LoadMapAsync(cancellationToken)
            : [await FindRegionAsync(region, cancellationToken)];

        var changes = new List<(Instant At, object Item)>();
        foreach (var item in regions)
        {
            foreach (var queue in item.Sectors.SelectMany(sector => sector.Queues))
            {
                if (queue.IsOutageNow && queue.CurrentOutageEndsAt is { } ends)
                {
                    changes.Add((ends, new { at = Local(ends), change = "power returns", region = item.Name, queue = queue.Number, name = queue.Name }));
                }

                if (queue.NextOutageStartsAt is { } starts)
                {
                    changes.Add((starts, new { at = Local(starts), change = "outage starts", region = item.Name, queue = queue.Number, name = queue.Name }));
                }
            }
        }

        return changes.OrderBy(change => change.At).Take(Math.Clamp(limit ?? 15, 1, 30)).Select(change => change.Item).ToList();
    }

    private async Task<object> GetRegionScheduleAsync(
        [Description("The region name or code.")] string region,
        [Description("The day as yyyy-MM-dd in Kyiv time; empty means today.")] string? date,
        CancellationToken cancellationToken)
    {
        var found = await FindRegionAsync(region, cancellationToken);
        var zone = DateTimeZoneProviders.Tzdb[TimeZoneId];
        var day = string.IsNullOrWhiteSpace(date)
            ? _clock.GetCurrentInstant().InZone(zone).Date
            : ParseDate(date);
        var from = day.AtStartOfDayInZone(zone).ToInstant();
        var to = day.PlusDays(1).AtStartOfDayInZone(zone).ToInstant();

        var list = await _schedules.GetListAsync(found.RegionId, null, 1, PageSize, cancellationToken);
        var queues = found.Sectors.SelectMany(sector => sector.Queues).ToDictionary(queue => queue.QueueId);
        var intervals = new Dictionary<Guid, List<(Instant Start, Instant End)>>();

        foreach (var schedule in list.Items.Where(item => item.StartsAt < to && item.EndsAt > from))
        {
            var details = await _schedules.GetAsync(schedule.Id, cancellationToken);
            foreach (var slot in details?.Slots.Where(slot => slot.StartsAt < to && slot.EndsAt > from) ?? [])
            {
                if (!intervals.TryGetValue(slot.QueueId, out var queueIntervals))
                {
                    queueIntervals = [];
                    intervals[slot.QueueId] = queueIntervals;
                }

                queueIntervals.Add((slot.StartsAt, slot.EndsAt));
            }
        }

        return new
        {
            region = found.Name,
            date = LocalDatePattern.Iso.Format(day),
            outages = intervals
                .Where(pair => queues.ContainsKey(pair.Key))
                .OrderBy(pair => queues[pair.Key].Number)
                .Select(pair => new
                {
                    queue = queues[pair.Key].Number,
                    name = queues[pair.Key].Name,
                    periods = Merge(pair.Value).Select(period => $"{Time(period.Start)}-{Time(period.End)}")
                })
        };
    }

    // ---- moderator read

    private async Task<object> GetCapacityAsync(CancellationToken cancellationToken)
    {
        var page = await _capacity.GetListAsync(1, PageSize, cancellationToken);
        return page.Items.Select(item => new
        {
            region = item.Name,
            capacityMw = item.CapacityMw,
            totalLoadMw = item.TotalLoadMw,
            deficitMw = item.DeficitMw
        });
    }

    private async Task<object> GetFactorsAsync(CancellationToken cancellationToken)
    {
        var page = await _factors.GetListAsync(1, PageSize, cancellationToken);
        return page.Items.Select(item => new
        {
            key = item.Key,
            name = item.Name.En,
            nameUk = item.Name.Uk,
            weight = item.Weight.Value,
            enabled = item.Weight.Enabled
        });
    }

    private async Task<object> GetAlgorithmsAsync(CancellationToken cancellationToken)
    {
        var page = await _algorithms.GetListAsync(1, PageSize, cancellationToken);
        return page.Items.Select(item => new
        {
            key = item.Key,
            name = item.Name.En,
            nameUk = item.Name.Uk,
            available = item.Available,
            active = item.IsActive
        });
    }

    private async Task<object> GetPluginsAsync(CancellationToken cancellationToken)
    {
        var page = await _plugins.GetListAsync(1, PageSize, cancellationToken);
        return page.Items.Select(item => new
        {
            id = item.Id,
            name = item.Name.En,
            nameUk = item.Name.Uk,
            version = item.Version,
            enabled = item.Enabled,
            builtIn = item.IsBuiltIn,
            loaded = item.Loaded,
            loadError = item.LoadError
        });
    }

    private async Task<object> GetCalculationsAsync(
        [Description("A region name or code; leave empty for all regions.")] string? region,
        [Description("How many runs to return (1-20, default 10).")] int? limit,
        CancellationToken cancellationToken)
    {
        Guid? regionId = null;
        var all = await LoadRegionsAsync(cancellationToken);
        var names = all.ToDictionary(item => item.Id, item => item.Name);

        if (!string.IsNullOrWhiteSpace(region))
        {
            regionId = FindRegion(all, region).Id;
        }

        var page = await _calculations.GetListAsync(regionId, null, 1, Math.Clamp(limit ?? 10, 1, 20), cancellationToken);
        return page.Items.Select(item => new
        {
            region = names.GetValueOrDefault(item.RegionId),
            algorithm = item.SolverKey,
            status = item.Status.ToString(),
            slots = item.ResultSlotCount,
            warnings = item.Warnings,
            error = item.Error,
            createdAt = Local(item.CreatedAt),
            finishedAt = Local(item.FinishedAt)
        });
    }

    private async Task<object> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await _settings.GetAsync(cancellationToken);
        return GenerationSettings(settings);
    }

    // ---- moderator write

    private async Task<object> SetRegionCapacityAsync(
        [Description("The region name or code.")] string region,
        [Description("The capacity in MW (0 or more); null clears it.")] decimal? capacityMw,
        CancellationToken cancellationToken)
    {
        var found = FindRegion(await LoadRegionsAsync(cancellationToken), region);
        var request = new UpdateRegionCapacityRequest { CapacityMw = capacityMw };
        await ValidateAsync(request, cancellationToken);

        var updated = await _capacity.UpdateAsync(found.Id, request, cancellationToken)
            ?? throw new DomainException("The region was not found.");
        return new { ok = true, region = updated.Name, capacityMw = updated.CapacityMw, deficitMw = updated.DeficitMw };
    }

    private async Task<object> SetFactorWeightAsync(
        [Description("The factor key, for example 'weather'.")] string factorKey,
        [Description("The weight from 0 to 1.")] double weight,
        [Description("Whether the factor takes part in the generation.")] bool enabled,
        CancellationToken cancellationToken)
    {
        var page = await _factors.GetListAsync(1, PageSize, cancellationToken);
        var factor = page.Items.FirstOrDefault(item => string.Equals(item.Key, factorKey.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException($"There is no factor '{factorKey}'. Known: {string.Join(", ", page.Items.Select(item => item.Key))}.");
        var request = new UpdateFactorWeightRequest { Weight = weight, Enabled = enabled };
        await ValidateAsync(request, cancellationToken);

        var updated = await _factors.UpdateWeightAsync(factor.Id, request, cancellationToken)
            ?? throw new DomainException("The factor was not found.");
        return new { ok = true, key = updated.Key, weight = updated.Weight.Value, enabled = updated.Weight.Enabled };
    }

    private async Task<object> SelectAlgorithmAsync(
        [Description("The algorithm key, for example 'round-robin-fairness'.")] string algorithmKey,
        CancellationToken cancellationToken)
    {
        var request = new SelectActiveAlgorithmRequest { Key = algorithmKey.Trim() };
        await ValidateAsync(request, cancellationToken);

        var selected = await _algorithms.SelectActiveAsync(request, cancellationToken);
        return new { ok = true, key = selected.Key, active = selected.IsActive };
    }

    private async Task<object> GenerateSchedulesAsync(CancellationToken cancellationToken)
    {
        var queued = await _schedules.GenerateAsync(cancellationToken);
        return new { ok = true, queuedRegions = queued };
    }

    private async Task<object> UpdateGenerationSettingsAsync(
        [Description("The daily generation time as HH:mm.")] string? dailyGenerationTime,
        [Description("How many days ahead to plan (1-7).")] int? horizonDays,
        [Description("The slot length in minutes: 15, 30 or 60.")] int? slotLengthMinutes,
        [Description("Whether the system generates schedules by itself.")] bool? autoGenerationEnabled,
        [Description("Whether critical consumers may be cut as a last resort.")] bool? allowCriticalCuts,
        CancellationToken cancellationToken)
    {
        var current = await _settings.GetAsync(cancellationToken);
        var time = current.DailyGenerationTime;
        if (!string.IsNullOrWhiteSpace(dailyGenerationTime))
        {
            time = ParseTime(dailyGenerationTime);
        }

        var request = new UpdateGenerationSettingsRequest
        {
            DailyGenerationTime = time,
            HorizonDays = horizonDays ?? current.HorizonDays,
            SlotLengthMinutes = slotLengthMinutes ?? current.SlotLengthMinutes,
            AutoGenerationEnabled = autoGenerationEnabled ?? current.AutoGenerationEnabled,
            AllowCriticalCuts = allowCriticalCuts ?? current.AllowCriticalCuts
        };
        await ValidateAsync(request, cancellationToken);

        var updated = await _settings.UpdateGenerationAsync(request, cancellationToken);
        return new { ok = true, settings = GenerationSettings(updated) };
    }

    // ---- admin write

    private async Task<object> SetPluginEnabledAsync(
        [Description("The plugin id from get_plugins.")] Guid pluginId,
        [Description("true to enable, false to disable.")] bool enabled,
        CancellationToken cancellationToken)
    {
        var updated = await _plugins.SetEnabledAsync(pluginId, enabled, cancellationToken)
            ?? throw new DomainException("The plugin was not found.");
        return new { ok = true, plugin = updated.Name.En, enabled = updated.Enabled };
    }

    private async Task<object> AddGridSectorAsync(
        [Description("The region name or code.")] string region,
        [Description("The sector name.")] string name,
        [Description("The sector capacity in MW.")] decimal capacityMw,
        CancellationToken cancellationToken)
    {
        var found = FindRegion(await LoadRegionsAsync(cancellationToken), region);
        var request = new CreateGridSectorRequest { RegionId = found.Id, Name = name, CapacityMw = capacityMw };
        await ValidateAsync(request, cancellationToken);

        var created = await _sectors.CreateAsync(request, cancellationToken);
        return new { ok = true, id = created.Id, name = created.Name };
    }

    private async Task<object> UpdateGridSectorAsync(
        [Description("The sector id from get_region_status.")] Guid sectorId,
        [Description("The new sector name.")] string name,
        [Description("The new capacity in MW.")] decimal capacityMw,
        CancellationToken cancellationToken)
    {
        var request = new UpdateGridSectorRequest { Name = name, CapacityMw = capacityMw };
        await ValidateAsync(request, cancellationToken);

        var updated = await _sectors.UpdateAsync(sectorId, request, cancellationToken)
            ?? throw new DomainException("The sector was not found.");
        return new { ok = true, id = updated.Id, name = updated.Name };
    }

    private async Task<object> DeleteGridSectorAsync(
        [Description("The sector id from get_region_status.")] Guid sectorId,
        CancellationToken cancellationToken)
    {
        return DeleteOutcome(await _sectors.DeleteAsync(sectorId, cancellationToken));
    }

    private async Task<object> AddConsumerQueueAsync(
        [Description("The sector id from get_region_status.")] Guid sectorId,
        [Description("The queue number, unique within the sector.")] int number,
        [Description("The queue name.")] string name,
        [Description("Low, Normal, High or Critical.")] string priority,
        [Description("The load in MW.")] decimal loadMw,
        CancellationToken cancellationToken)
    {
        var request = new CreateConsumerQueueRequest
        {
            GridSectorId = sectorId,
            Number = number,
            Name = name,
            Priority = ParsePriority(priority),
            LoadMw = loadMw
        };
        await ValidateAsync(request, cancellationToken);

        var created = await _queues.CreateAsync(request, cancellationToken);
        return new { ok = true, id = created.Id, number = created.Number };
    }

    private async Task<object> UpdateConsumerQueueAsync(
        [Description("The queue id from get_region_status.")] Guid queueId,
        [Description("The new queue name.")] string name,
        [Description("Low, Normal, High or Critical.")] string priority,
        [Description("The new load in MW.")] decimal loadMw,
        CancellationToken cancellationToken)
    {
        var request = new UpdateConsumerQueueRequest { Name = name, Priority = ParsePriority(priority), LoadMw = loadMw };
        await ValidateAsync(request, cancellationToken);

        var updated = await _queues.UpdateAsync(queueId, request, cancellationToken)
            ?? throw new DomainException("The queue was not found.");
        return new { ok = true, id = updated.Id, number = updated.Number };
    }

    private async Task<object> DeleteConsumerQueueAsync(
        [Description("The queue id from get_region_status.")] Guid queueId,
        CancellationToken cancellationToken)
    {
        return DeleteOutcome(await _queues.DeleteAsync(queueId, cancellationToken));
    }

    // ---- plugin authoring (admin)

    private static object GetPluginAuthoringGuide() => new { guide = PluginAuthoringGuide.Text };

    private async Task<object> CheckPluginCodeAsync(
        [Description("What the plugin provides: factor, solver, widget, or several separated by commas (for example \"factor,widget\"): one class of each.")] string kind,
        [Description("The full C# source of the plugin.")] string code,
        CancellationToken cancellationToken)
    {
        var result = await _authoring.CheckAsync(
            new AuthorPluginRequest { Kind = ParseKind(kind), NameUk = "Перевірка", NameEn = "Check", Code = code },
            cancellationToken);
        return new { ok = result.Succeeded, errors = result.Errors };
    }

    private async Task<object> CreatePluginAsync(
        [Description("What the plugin provides: factor, solver, widget (a dashboard widget), or several separated by commas (for example \"factor,solver,widget\"): one class of each. The code may also declare plugin settings.")] string kind,
        [Description("The plugin name in Ukrainian.")] string nameUk,
        [Description("The plugin name in English.")] string nameEn,
        [Description("The full C# source of the plugin.")] string code,
        CancellationToken cancellationToken)
    {
        var result = await _authoring.CreateAsync(
            new AuthorPluginRequest { Kind = ParseKind(kind), NameUk = nameUk, NameEn = nameEn, Code = code },
            cancellationToken);
        return result.Succeeded
            ? new { ok = true, plugin = result.Plugin?.Name.En, enabled = result.Plugin?.Enabled, errors = result.Errors }
            : new { ok = false, plugin = (string?)null, enabled = (bool?)null, errors = result.Errors };
    }

    private static PluginKind ParseKind(string kind)
    {
        var result = (PluginKind)0;
        foreach (var part in (kind ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!Enum.TryParse<PluginKind>(part, ignoreCase: true, out var single) || !Enum.IsDefined(single))
            {
                throw new DomainException("The kind must be 'factor', 'solver' or 'widget', or several of them separated by commas.");
            }

            result |= single;
        }

        return result == 0 ? throw new DomainException("The kind must be 'factor', 'solver' or 'widget', or several of them separated by commas.") : result;
    }

    // ---- helpers

    private static LocalDate ParseDate(string text)
    {
        var parsed = LocalDatePattern.Iso.Parse(text.Trim());
        return parsed.Success ? parsed.Value : throw new DomainException("The date must look like 2026-11-15.");
    }

    private static LocalTime ParseTime(string text)
    {
        var parsed = LocalTimePattern.CreateWithInvariantCulture("HH:mm").Parse(text.Trim());
        return parsed.Success ? parsed.Value : throw new DomainException("The time must look like 00:05.");
    }

    private static object DeleteOutcome(DeleteResult result) => result switch
    {
        DeleteResult.Deleted => new { ok = true },
        DeleteResult.NotFound => throw new DomainException("It was not found."),
        _ => throw new DomainException("It cannot be deleted because other data depends on it.", DomainErrorKind.Conflict)
    };

    private static ConsumerPriority ParsePriority(string priority) =>
        Enum.TryParse<ConsumerPriority>(priority?.Trim(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new DomainException("The priority must be Low, Normal, High or Critical.");

    private static object GenerationSettings(SettingsResponse settings) => new
    {
        dailyGenerationTime = LocalTimePattern.CreateWithInvariantCulture("HH:mm").Format(settings.DailyGenerationTime),
        horizonDays = settings.HorizonDays,
        slotLengthMinutes = settings.SlotLengthMinutes,
        autoGenerationEnabled = settings.AutoGenerationEnabled,
        allowCriticalCuts = settings.AllowCriticalCuts
    };

    /// <summary>
    /// The chat bypasses the controllers, so the request validators run here too.
    /// </summary>
    private async Task ValidateAsync<T>(T request, CancellationToken cancellationToken)
        where T : class
    {
        var validator = _services.GetService<IValidator<T>>();
        if (validator is null)
        {
            return;
        }

        var result = await validator.ValidateAsync(request, cancellationToken);
        if (!result.IsValid)
        {
            throw new DomainException(string.Join(" ", result.Errors.Select(error => error.ErrorMessage)));
        }
    }

    private async Task<IReadOnlyList<RegionMapResponse>> LoadMapAsync(CancellationToken cancellationToken)
    {
        var page = await _overview.GetMapAsync(1, PageSize, cancellationToken);
        return page.Items;
    }

    /// <summary>
    /// Only names and codes: matching a region by name must not load every queue and slot of every region.
    /// </summary>
    private async Task<IReadOnlyList<RegionResponse>> LoadRegionsAsync(CancellationToken cancellationToken)
    {
        var page = await _regions.GetListAsync(1, PageSize, cancellationToken);
        return page.Items;
    }

    /// <summary>
    /// The region with its sectors, queues and outage state, loaded for that one region only.
    /// </summary>
    private async Task<RegionMapResponse> FindRegionAsync(string text, CancellationToken cancellationToken)
    {
        var found = FindRegion(await LoadRegionsAsync(cancellationToken), text);
        return await _overview.GetRegionMapAsync(found.Id, cancellationToken)
            ?? throw new DomainException("The region was not found.");
    }

    private static RegionResponse FindRegion(IReadOnlyList<RegionResponse> regions, string text)
    {
        var wanted = Normalize(text);

        var matches = regions.Where(region => Normalize(region.Name) == wanted || Normalize(region.Code) == wanted).ToList();
        if (matches.Count == 0)
        {
            matches = [.. regions.Where(region => wanted.Length > 0 && Normalize(region.Name).Contains(wanted, StringComparison.Ordinal))];
        }

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new DomainException($"No region matches '{text}'. Known regions: {string.Join(", ", regions.Select(region => region.Name))}."),
            _ => throw new DomainException($"'{text}' matches several regions: {string.Join(", ", matches.Select(region => region.Name))}. Ask which one.")
        };
    }

    private static string Normalize(string text)
    {
        var value = text.Trim().ToLowerInvariant().Replace("’", "'").Replace("ʼ", "'");
        foreach (var word in new[] { "область", "обл.", "oblast", "м.", "місто", "city" })
        {
            value = value.Replace(word, string.Empty, StringComparison.Ordinal);
        }

        return value.Replace("-", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    private static List<(Instant Start, Instant End)> Merge(List<(Instant Start, Instant End)> intervals)
    {
        var merged = new List<(Instant Start, Instant End)>();
        foreach (var interval in intervals.OrderBy(item => item.Start))
        {
            if (merged.Count > 0 && merged[^1].End >= interval.Start)
            {
                merged[^1] = (merged[^1].Start, Instant.Max(merged[^1].End, interval.End));
            }
            else
            {
                merged.Add(interval);
            }
        }

        return merged;
    }

    private static string Time(Instant instant) =>
        LocalTimePattern.CreateWithInvariantCulture("HH:mm").Format(instant.InZone(DateTimeZoneProviders.Tzdb[TimeZoneId]).TimeOfDay);

    private static string? Local(Instant? instant) =>
        instant is null
            ? null
            : LocalDateTimePattern.CreateWithInvariantCulture("yyyy-MM-dd HH:mm")
                .Format(instant.Value.InZone(DateTimeZoneProviders.Tzdb[TimeZoneId]).LocalDateTime);
}
