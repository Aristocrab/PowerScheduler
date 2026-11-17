namespace PowerScheduler.Application.Features.PluginAuthoring;

/// <summary>
/// What the AI needs to know to write a plugin (a factor, an algorithm, a dashboard widget, with settings); the chat hands it over on request.
/// </summary>
public static class PluginAuthoringGuide
{
    public const string Text = """
        You write ONE C# source file. By default it has ONE public class that implements IScheduleFactor (a factor), IScheduleSolver (an algorithm) or IDashboardWidget (a dashboard widget). When the user asks for several things that belong together (for example a factor and a widget that shows it), the same file may hold ONE class of each kind, and you pass every kind to the tools separated by commas, for example kind = "factor,widget"; never two classes of the same kind, and never a kind you did not list. The same file may also contain ONE more public class that implements IPluginSettings (the settings of the plugin). The system compiles it; you never produce a DLL.

        RULES
        - Up to 200 lines and 20 KB. Public sealed classes with a public parameterless constructor. No namespace is required.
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

        WIDGET (IDashboardWidget)
        - A block on the dashboard. kind = "widget". string Key; IReadOnlyDictionary<string, string> DisplayNames (the title, both "uk" and "en"); WidgetSize Size, ALWAYS declared explicitly. The default is SMALL: `public WidgetSize Size => WidgetSize.Small;` is a compact 1x1 card, and it is what almost every widget should be. Small fits a StatWidgetContent (one value like "queues without power": the caption is the widget title, Value is the big number) and a very short TextWidgetContent (one short sentence, no list). A large widget (WidgetSize.Half, a 3x2 block that takes the whole width of the widgets column) is ONLY for content that cannot fit a small card: a BarChartWidgetContent (a chart) or a TableWidgetContent (a table), or a text with a list of several items. Never make a widget large just to look bigger or to have room for a longer title. If the user asks for "a widget" without saying what it should show, make it a small one with a single value. Do not use Full. The test run rejects a mismatch;
          Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken).
        - You only describe what to show; the site draws it. Return exactly one of: StatWidgetContent { Label, Value, Hint?, Tone (Normal, Good, Warning, Alert) } for one number (by default set Label to an empty string "" and leave Hint out: the site then shows the widget title as the caption. Set a Label only when the caption must differ from the title, and a Hint only when a detail is really important and cannot be read from the title and Value; never use them to repeat or explain the title or the value); TableWidgetContent { Columns, Rows } (up to 10 columns and 50 rows, every row has a cell per column); BarChartWidgetContent { Bars = list of BarPoint { Label, Value }, Unit? } (up to 30 bars); TextWidgetContent { Text?, Items } (a paragraph and/or up to 30 list items). All texts are plain text, never markup.
        - WidgetContext: Language ("uk" or "en": write every text in it), Now (NodaTime Instant), Regions (IReadOnlyList<RegionSnapshot>: Code, Name in Ukrainian, NameEnglish (null if unknown), QueueCount, QueuesWithoutPowerNow, OutageLoadMw, Queues of QueueSnapshot { Number, Name, LoadMw, IsOutageNow, CurrentOutageEndsAt?, NextOutageStartsAt? }), Settings, Logger, Http (the same rules as in a factor).
        - The result is cached for a minute and the call is cut off after 5 seconds. Keep it fast and catch HTTP errors: when something fails, return a TextWidgetContent that says so instead of throwing.
        - A widget works only when the plugin is switched on, and everyone (also guests) sees it. Do not put secrets or personal data in it.

        SETTINGS (IPluginSettings)
        - Optional, in any kind of plugin. IReadOnlyList<SettingField> Fields. An admin fills them in on the Settings page; the site draws the form. Read the values with context.Settings.GetString("key"), GetNumber("key") (double?) or GetBool("key") (bool?); null means not set and no default.
        - SettingField { Key (kebab-case, unique), DisplayNames (both "uk" and "en"), Descriptions? (both languages), Type, Required, Default (text; numbers use '.', toggles "true" or "false"), Min, Max (numbers), Options (for Select: SettingOption { Value, DisplayNames }) }. Types: Text, Number, Toggle, Select, Secret. A Secret (for example an API key) is stored encrypted and has no Default.
        - The settings reach factors and algorithms too (FactorContext.Settings, SchedulingProblem.Settings). At most 30 fields. The test run uses the defaults.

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

        EXAMPLE WIDGET WITH A SETTING
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;
        using System.Threading.Tasks;
        using PowerScheduler.PluginContract;

        public sealed class BusiestRegionWidget : IDashboardWidget
        {
            public string Key => "busiest-region";
            public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
            {
                ["uk"] = "Найбільше відключень",
                ["en"] = "Most outages"
            };

            public Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken)
            {
                var top = (int)(context.Settings.GetNumber("rows") ?? 3);
                var rows = context.Regions
                    .OrderByDescending(region => region.QueuesWithoutPowerNow)
                    .Take(top)
                    .Select(region => (IReadOnlyList<string>)new[] { region.Name, region.QueuesWithoutPowerNow.ToString() })
                    .ToList();
                return Task.FromResult<WidgetContent>(new TableWidgetContent
                {
                    Columns = context.Language == "en" ? new[] { "Region", "Queues off" } : new[] { "Регіон", "Черг без світла" },
                    Rows = rows
                });
            }
        }

        public sealed class BusiestRegionSettings : IPluginSettings
        {
            public IReadOnlyList<SettingField> Fields { get; } = new[]
            {
                new SettingField
                {
                    Key = "rows",
                    DisplayNames = new Dictionary<string, string> { ["uk"] = "Скільки рядків", ["en"] = "How many rows" },
                    Type = SettingFieldType.Number,
                    Default = "3",
                    Min = 1,
                    Max = 10
                }
            };
        }

        WORKFLOW
        1. Write the code. 2. Call check_plugin_code and fix every error it reports (it compiles and analyses the code, it does not run it). 3. Call create_plugin; the admin sees the code and confirms. If the confirmed run fails, create_plugin returns the reason: fix the code and call it again (at most 3 attempts). 4. Tell the admin the plugin exists but is switched off and where to switch it on (Plugins page or by asking you).
        """;
}
