using System.Reflection;
using System.Runtime.Loader;
using NodaTime;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.PluginAuthoring;

public sealed class PluginSmokeTestOutcome
{
    public string? Key { get; init; }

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
        var types = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsPublic: true }
                           && (typeof(IScheduleFactor).IsAssignableFrom(type) || typeof(IScheduleSolver).IsAssignableFrom(type)))
            .ToList();
        if (types.Count != 1)
        {
            return Failed($"The code must contain exactly one public class that implements {(kind == PluginKind.Factor ? nameof(IScheduleFactor) : nameof(IScheduleSolver))}; found {types.Count}.");
        }

        var type = types[0];
        if (type.GetConstructor(Type.EmptyTypes) is null)
        {
            return Failed($"{type.Name} needs a public parameterless constructor.");
        }

        var instance = Activator.CreateInstance(type);
        return instance switch
        {
            IScheduleFactor factor when kind == PluginKind.Factor => await RunFactorAsync(factor, limit, cancellationToken),
            IScheduleSolver solver when kind == PluginKind.Solver => await RunSolverAsync(solver, limit, cancellationToken),
            _ => Failed($"The class implements the wrong interface: a {kind.ToString().ToLowerInvariant()} was expected.")
        };
    }

    private static async Task<PluginSmokeTestOutcome> RunFactorAsync(IScheduleFactor factor, TimeSpan limit, CancellationToken cancellationToken)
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
            Slots = slots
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

    private static async Task<PluginSmokeTestOutcome> RunSolverAsync(IScheduleSolver solver, TimeSpan limit, CancellationToken cancellationToken)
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
                AllowCriticalCuts = allowCriticalCuts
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
