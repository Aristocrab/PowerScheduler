using System.Reflection;
using System.Runtime.Loader;
using NodaTime;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.PluginAuthoring;

public sealed class PluginSmokeTestOutcome
{
    /// <summary>The key of the first component (a factor, then an algorithm, then a widget); the plugin file is named after it.</summary>
    public string? Key { get; init; }

    /// <summary>The key of every component the plugin provides, with its kind.</summary>
    public IReadOnlyList<(PluginKind Kind, string Key)> Keys { get; init; } = [];

    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool Succeeded => Errors.Count == 0 && Key is not null;
}

/// <summary>
/// Loads a freshly compiled plugin into a throw-away load context, checks that it follows the contract and runs
/// it once on a small made-up problem. It RUNS the plugin's code, so it must only be used after an admin
/// confirmed that code.
/// </summary>
public static class PluginSmokeTest
{
    /// <summary>
    /// Long enough for a factor that asks a web service (each request may take up to 10 seconds).
    /// </summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(12);

    private const int SlotCount = 24;

    public static Task<PluginSmokeTestOutcome> RunAsync(byte[] assemblyBytes, PluginKind kind, CancellationToken cancellationToken) =>
        RunAsync(assemblyBytes, kind, DefaultTimeout, cancellationToken);

    public static async Task<PluginSmokeTestOutcome> RunAsync(
        byte[] assemblyBytes,
        PluginKind kind,
        TimeSpan limit,
        CancellationToken cancellationToken)
    {
        var context = new ThrowAwayContext();
        try
        {
            using var stream = new MemoryStream(assemblyBytes);
            var assembly = context.LoadFromStream(stream);
            return await InspectAndRunAsync(assembly, kind, limit, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Failed($"The plugin could not be loaded: {exception.GetBaseException().Message}");
        }
        finally
        {
            context.Unload();
        }
    }

    private static async Task<PluginSmokeTestOutcome> InspectAndRunAsync(Assembly assembly, PluginKind kind, TimeSpan limit, CancellationToken cancellationToken)
    {
        var publicClasses = assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false, IsPublic: true }).ToList();

        // One class of every kind the plugin was asked to provide, and none of a kind it was not asked for.
        var components = new List<(PluginKind Kind, Type Type)>();
        foreach (var (candidate, contract) in new[]
                 {
                     (PluginKind.Factor, typeof(IScheduleFactor)),
                     (PluginKind.Solver, typeof(IScheduleSolver)),
                     (PluginKind.Widget, typeof(IDashboardWidget))
                 })
        {
            var found = publicClasses.Where(type => contract.IsAssignableFrom(type)).ToList();
            if (kind.HasFlag(candidate))
            {
                if (found.Count != 1)
                {
                    return Failed($"The code must contain exactly one public class that implements {contract.Name}; found {found.Count}.");
                }

                components.Add((candidate, found[0]));
            }
            else if (found.Count > 0)
            {
                return Failed($"The code contains a class that implements {contract.Name}, but the kind does not include '{candidate.ToString().ToLowerInvariant()}'. List every kind the plugin provides, for example 'factor,widget'.");
            }
        }

        foreach (var (_, type) in components)
        {
            if (type.GetConstructor(Type.EmptyTypes) is null)
            {
                return Failed($"{type.Name} needs a public parameterless constructor.");
            }
        }

        // A plugin may also declare settings, in one more class. They are checked and their defaults are what the run sees.
        var settingsTypes = publicClasses.Where(candidate => typeof(IPluginSettings).IsAssignableFrom(candidate)).ToList();
        if (settingsTypes.Count > 1)
        {
            return Failed("The code may contain at most one public class that implements IPluginSettings.");
        }

        var settings = PluginSettings.Empty;
        if (settingsTypes.Count == 1)
        {
            if (settingsTypes[0].GetConstructor(Type.EmptyTypes) is null)
            {
                return Failed($"{settingsTypes[0].Name} needs a public parameterless constructor.");
            }

            if (Activator.CreateInstance(settingsTypes[0]) is not IPluginSettings declaration)
            {
                return Failed($"{settingsTypes[0].Name} could not be created.");
            }

            try
            {
                PluginSettingsRules.Validate(declaration);
            }
            catch (InvalidOperationException exception)
            {
                return Failed(exception.Message);
            }

            var defaults = new Dictionary<string, string>();
            foreach (var field in declaration.Fields)
            {
                if (field.Default is not null)
                {
                    defaults[field.Key] = field.Default;
                }
            }

            settings = new PluginSettings(defaults);
        }

        var keys = new List<(PluginKind Kind, string Key)>();
        foreach (var (componentKind, type) in components)
        {
            var instance = Activator.CreateInstance(type);
            var outcome = instance switch
            {
                IScheduleFactor factor when componentKind == PluginKind.Factor => await RunFactorAsync(factor, settings, limit, cancellationToken),
                IScheduleSolver solver when componentKind == PluginKind.Solver => await RunSolverAsync(solver, settings, limit, cancellationToken),
                IDashboardWidget widget when componentKind == PluginKind.Widget => await RunWidgetAsync(widget, settings, limit, cancellationToken),
                _ => Failed($"The class {type.Name} implements the wrong interface.")
            };

            if (!outcome.Succeeded)
            {
                return outcome;
            }

            keys.Add((componentKind, outcome.Key!));
        }

        return new PluginSmokeTestOutcome { Key = keys[0].Key, Keys = keys };
    }

    private static async Task<PluginSmokeTestOutcome> RunWidgetAsync(IDashboardWidget widget, PluginSettings settings, TimeSpan limit, CancellationToken cancellationToken)
    {
        var header = CheckHeader(widget.Key, widget.DisplayNames, "Widget");
        if (header is not null)
        {
            return header;
        }

        // The same guarded client the widget gets when it really runs.
        using var http = new HttpClient(PluginHttp.CreateHandler()) { Timeout = PluginHttp.RequestTimeout };
        foreach (var language in PluginLanguages.All)
        {
            var context = new WidgetContext
            {
                Language = language,
                Now = Start,
                Regions = SampleRegions(),
                Settings = settings,
                Http = http
            };

            var (content, error) = await ExecuteAsync(token => widget.BuildAsync(context, token), limit, cancellationToken);
            if (content is null)
            {
                return Failed(error ?? "BuildAsync returned nothing.");
            }

            try
            {
                PluginWidgetsService.ToResponse(content);
            }
            catch (InvalidOperationException exception)
            {
                return Failed(exception.Message);
            }

            // Small is the default: one value or a short text. Only a chart or a table (or a text with a list) is a large block.
            if (content is StatWidgetContent && widget.Size != WidgetSize.Small)
            {
                return Failed("A widget that shows one value (StatWidgetContent) must declare `public WidgetSize Size => WidgetSize.Small;`, so it is a small card like the key figures.");
            }

            if (content is TableWidgetContent or BarChartWidgetContent && widget.Size == WidgetSize.Small)
            {
                return Failed("A table or a chart does not fit a small card. Declare `public WidgetSize Size => WidgetSize.Half;` for it (a large widget is only for a chart or a table).");
            }

            if (content is TextWidgetContent { Items.Count: > 3 } && widget.Size == WidgetSize.Small)
            {
                return Failed("A text with a list of more than 3 items does not fit a small card. Declare `public WidgetSize Size => WidgetSize.Half;`, or show fewer items.");
            }
        }

        return new PluginSmokeTestOutcome { Key = widget.Key };
    }

    private static List<RegionSnapshot> SampleRegions() =>
    [
        new RegionSnapshot
        {
            Code = "UA-46",
            Name = "Львівська область",
            QueueCount = 2,
            QueuesWithoutPowerNow = 1,
            OutageLoadMw = 9m,
            Queues =
            [
                new QueueSnapshot { Number = 1, Name = "Житловий сектор 1", LoadMw = 9m, IsOutageNow = true, CurrentOutageEndsAt = Start.Plus(Duration.FromHours(3)) },
                new QueueSnapshot { Number = 2, Name = "Промисловість 2", LoadMw = 14m, IsOutageNow = false, NextOutageStartsAt = Start.Plus(Duration.FromHours(6)) }
            ]
        },
        new RegionSnapshot { Code = "UA-30", Name = "м. Київ", QueueCount = 0, QueuesWithoutPowerNow = 0, OutageLoadMw = 0m, Queues = [] }
    ];

    private static async Task<PluginSmokeTestOutcome> RunFactorAsync(IScheduleFactor factor, PluginSettings settings, TimeSpan limit, CancellationToken cancellationToken)
    {
        var header = CheckHeader(factor.Key, factor.DisplayNames, "Factor");
        if (header is not null)
        {
            return header;
        }

        if (double.IsNaN(factor.DefaultWeight) || factor.DefaultWeight is < 0 or > 1)
        {
            return Failed("DefaultWeight must be a number from 0 to 1.");
        }

        // The same guarded client the factor gets when it really runs: public addresses only.
        using var http = new HttpClient(PluginHttp.CreateHandler()) { Timeout = PluginHttp.RequestTimeout };
        var slots = Slots();
        var context = new FactorContext
        {
            Http = http,
            RegionId = Guid.NewGuid(),
            RegionCode = "UA-99",
            TimeZone = DateTimeZoneProviders.Tzdb["Europe/Kyiv"],
            Period = new Interval(Start, Start.Plus(Duration.FromHours(SlotCount))),
            Slots = slots,
            Settings = settings
        };

        var (result, error) = await ExecuteAsync(token => factor.EvaluateAsync(context, token), limit, cancellationToken);
        if (result is null)
        {
            return Failed(error ?? "EvaluateAsync returned nothing.");
        }

        var errors = new List<string>();
        if (result.Scores is null)
        {
            errors.Add("The result has no Scores.");
        }
        else
        {
            if (result.FactorKey != factor.Key)
            {
                errors.Add($"The result FactorKey '{result.FactorKey}' must equal the factor Key '{factor.Key}'.");
            }

            var indexes = result.Scores.Select(score => score.SlotIndex).ToList();
            if (indexes.Count != SlotCount || indexes.Distinct().Count() != SlotCount || indexes.Any(index => index is < 0 or >= SlotCount))
            {
                errors.Add($"There must be exactly one score for every slot index 0..{SlotCount - 1}.");
            }

            if (result.Scores.Any(score => double.IsNaN(score.Tolerance) || score.Tolerance is < 0 or > 1))
            {
                errors.Add("Every Tolerance must be a number from 0 to 1.");
            }
        }

        return errors.Count > 0 ? new PluginSmokeTestOutcome { Errors = errors } : new PluginSmokeTestOutcome { Key = factor.Key };
    }

    private static async Task<PluginSmokeTestOutcome> RunSolverAsync(IScheduleSolver solver, PluginSettings settings, TimeSpan limit, CancellationToken cancellationToken)
    {
        var header = CheckHeader(solver.Key, solver.DisplayNames, "Solver");
        if (header is not null)
        {
            return header;
        }

        var queues = Enumerable.Range(1, 6)
            .Select(number => new QueueDescriptor
            {
                QueueId = Guid.NewGuid(),
                GridSectorId = Guid.NewGuid(),
                Number = number,
                PriorityLevel = number == 6 ? 3 : number % 3,
                LoadMw = 4m + number
            })
            .ToList();
        var critical = queues[^1];

        foreach (var allowCriticalCuts in new[] { true, false })
        {
            var problem = new SchedulingProblem
            {
                RegionId = Guid.NewGuid(),
                RegionCode = "UA-46",
                RegionName = "Львівська область",
                TimeZone = DateTimeZoneProviders.Tzdb["Europe/Kyiv"],
                CapacityMw = 100m,
                TotalLoadMw = 112m,
                Period = new Interval(Start, Start.Plus(Duration.FromHours(SlotCount))),
                Slots = Slots(),
                Queues = queues,
                Constraints = [],
                FactorScores = [],
                RequiredOutageLoadMw = 12m,
                AllowCriticalCuts = allowCriticalCuts,
                Settings = settings
            };

            var (solution, error) = await ExecuteAsync(token => solver.SolveAsync(problem, token), limit, cancellationToken);
            if (solution is null)
            {
                return Failed(error ?? "SolveAsync returned nothing.");
            }

            var errors = new List<string>();
            var assignments = solution.Assignments ?? [];
            if (assignments.Any(a => a.SlotIndex is < 0 or >= SlotCount))
            {
                errors.Add($"Every SlotIndex must be in 0..{SlotCount - 1}.");
            }

            if (assignments.Any(a => queues.All(q => q.QueueId != a.QueueId)))
            {
                errors.Add("An assignment refers to a queue that is not in the problem.");
            }

            if (assignments.GroupBy(a => (a.QueueId, a.SlotIndex)).Any(group => group.Count() > 1))
            {
                errors.Add("The same queue is assigned twice in the same slot.");
            }

            if (!allowCriticalCuts && assignments.Any(a => a.QueueId == critical.QueueId))
            {
                errors.Add("A critical queue was switched off although AllowCriticalCuts is false.");
            }

            if (errors.Count > 0)
            {
                return new PluginSmokeTestOutcome { Errors = errors };
            }
        }

        return new PluginSmokeTestOutcome { Key = solver.Key };
    }

    private static PluginSmokeTestOutcome? CheckHeader(string key, IReadOnlyDictionary<string, string> names, string owner)
    {
        if (!PluginKey.IsValid(key))
        {
            return Failed($"The Key '{key}' must be lowercase kebab-case, for example 'rain-risk'.");
        }

        try
        {
            LocalizedNames.FromComponent(names, $"{owner} '{key}'");
        }
        catch (DomainException exception)
        {
            return Failed(exception.Message);
        }

        return null;
    }

    private static async Task<(T? Result, string? Error)> ExecuteAsync<T>(Func<CancellationToken, Task<T>> run, TimeSpan limit, CancellationToken cancellationToken)
        where T : class
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(limit);

        try
        {
            // Task.Run keeps a plugin that blocks its thread from freezing the request; it still gets only the timeout.
            var task = Task.Run(() => run(timeout.Token), CancellationToken.None);
            var finished = await Task.WhenAny(task, Task.Delay(limit + TimeSpan.FromMilliseconds(500), cancellationToken));
            if (finished != task)
            {
                return (null, $"The test run took longer than {limit.TotalSeconds:0} seconds.");
            }

            return (await task, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, $"The test run took longer than {limit.TotalSeconds:0} seconds.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return (null, $"The plugin threw an exception in the test run: {exception.GetBaseException().Message}");
        }
    }

    private static readonly Instant Start = Instant.FromUtc(2026, 1, 15, 0, 0);

    private static List<SlotDescriptor> Slots() =>
        [.. Enumerable.Range(0, SlotCount).Select(index => new SlotDescriptor
        {
            Index = index,
            Interval = new Interval(Start.Plus(Duration.FromHours(index)), Start.Plus(Duration.FromHours(index + 1)))
        })];

    private static PluginSmokeTestOutcome Failed(string error) => new() { Errors = [error] };

    /// <summary>
    /// Collectible, so the compiled assembly goes away after the test; the contract and NodaTime come from the host.
    /// </summary>
    private sealed class ThrowAwayContext : AssemblyLoadContext
    {
        public ThrowAwayContext()
            : base("plugin-smoke-test", isCollectible: true)
        {
        }

        protected override Assembly? Load(AssemblyName assemblyName) => null;
    }
}
