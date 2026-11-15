namespace PowerScheduler.Application.Features.PluginAuthoring;

/// <summary>
/// What the AI needs to know to write a factor or an algorithm; the chat hands it over on request.
/// </summary>
public static class PluginAuthoringGuide
{
    public const string Text = """
        You write ONE C# source file with ONE public class that implements IScheduleFactor (a factor) or IScheduleSolver (an algorithm). The system compiles it; you never produce a DLL.

        RULES
        - Up to 200 lines and 20 KB. Public sealed class with a public parameterless constructor. No namespace is required.
        - Use only: System, System.Collections.Generic, System.Linq, System.Globalization, System.Text, System.Text.Json, System.Net.Http.Json, System.Threading (CancellationToken only), System.Threading.Tasks, Microsoft.Extensions.Logging, NodaTime, PowerScheduler.PluginContract, and from System.Net.Http only HttpClient, HttpRequestMessage, HttpResponseMessage, HttpMethod, HttpContent, StringContent, HttpRequestException.
        - Forbidden: files, processes, sockets, creating your own HttpClient (use context.Http), reflection (typeof, GetType, Activator), Environment, Console, threads, Task.Run, unsafe or native code, assembly attributes. The code is checked and an admin reads it before it is saved.
        - Key: lowercase kebab-case (for example "rain-risk"), unique among all factors or algorithms.
        - DisplayNames: a dictionary with BOTH "uk" and "en" entries (the names in Ukrainian and English). Pass the same two names as nameUk and nameEn.
        - The plugin is created switched OFF; an admin switches it on.
        - The code runs once on a made-up problem (24 hourly slots) and must finish within 12 seconds. A factor that uses HTTP really calls the service during that run.

        FACTOR (IScheduleFactor)
        - string Key; IReadOnlyDictionary<string, string> DisplayNames; double DefaultWeight (0..1);
          Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken).
        - FactorContext: RegionId (Guid), RegionCode (string, like "UA-46"), TimeZone (NodaTime DateTimeZone, Europe/Kyiv), Period (Interval), Slots (IReadOnlyList<SlotDescriptor> with Index and Interval).
        - Return FactorResult { FactorKey = Key, Scores = one SlotScore { SlotIndex, Tolerance } per slot }. Tolerance is 0..1: 1 means an outage is well tolerated in that slot, 0 means it should be avoided.
        - A slot's local time: context.Slots[i].Interval.Start.InZone(context.TimeZone).
        - context.Logger is a Microsoft.Extensions.Logging ILogger (for example context.Logger.LogInformation("Loaded {Count} values", n)); it writes to the server log. Log failures and surprises, not every slot.
        - context.Http is the only way to make HTTP requests (for example a forecast from a public JSON API). Public addresses only (never localhost or private networks), 10 seconds per request, 1 MB per response. Always catch HttpRequestException (and TaskCanceledException) and fall back to neutral scores (Tolerance 0.5) instead of throwing, so a web outage does not break the schedule. Parse JSON with System.Text.Json (JsonDocument).

        ALGORITHM (IScheduleSolver)
        - string Key; IReadOnlyDictionary<string, string> DisplayNames;
          Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken).
        - SchedulingProblem: RegionId, RegionCode (like "UA-30" for the city of Kyiv), RegionName, TimeZone (NodaTime), CapacityMw, TotalLoadMw, Slots, Queues (QueueDescriptor: QueueId, GridSectorId, Number, PriorityLevel 0 low..3 critical, LoadMw), FactorScores (WeightedFactorScores: FactorKey, Weight, Scores), RequiredOutageLoadMw (the load that must be without power in EVERY slot), AllowCriticalCuts (when false never switch off a queue with PriorityLevel 3). The algorithm runs for every region with queues, also when RequiredOutageLoadMw is 0, so it may decide by RegionCode.
        - Return SchedulingSolution { Assignments = list of OutageAssignment { QueueId, SlotIndex } } (a queue without power in a slot). Never assign the same queue twice in one slot. Warnings (list of strings) is optional.
        - Weighted tolerance of a slot: sum over FactorScores of Weight * score.Tolerance for that SlotIndex.

        EXAMPLE FACTOR
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;
        using System.Threading.Tasks;
        using PowerScheduler.PluginContract;

        public sealed class WeekendFactor : IScheduleFactor
        {
            public string Key => "weekend";
            public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
            {
                ["uk"] = "Вихідні",
                ["en"] = "Weekend"
            };
            public double DefaultWeight => 0.5;

            public Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
            {
                var scores = context.Slots.Select(slot => new SlotScore
                {
                    SlotIndex = slot.Index,
                    Tolerance = slot.Interval.Start.InZone(context.TimeZone).DayOfWeek >= NodaTime.IsoDayOfWeek.Saturday ? 1.0 : 0.0
                }).ToList();
                return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });
            }
        }

        WORKFLOW
        1. Write the code. 2. Call check_plugin_code and fix every error it reports (it compiles and analyses the code, it does not run it). 3. Call create_plugin; the admin sees the code and confirms. If the confirmed run fails, create_plugin returns the reason: fix the code and call it again (at most 3 attempts). 4. Tell the admin the plugin exists but is switched off and where to switch it on (Plugins page or by asking you).
        """;
}
