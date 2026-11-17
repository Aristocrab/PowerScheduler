using PowerScheduler.Application.Features.PluginAuthoring;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class PluginAuthoringTests
{
    private const string GoodFactor = """
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;
        using System.Threading.Tasks;
        using PowerScheduler.PluginContract;

        public sealed class RainRiskFactor : IScheduleFactor
        {
            public string Key => "rain-risk";

            public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
            {
                ["uk"] = "Ризик дощу",
                ["en"] = "Rain risk"
            };

            public double DefaultWeight => 0.4;

            public Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
            {
                var scores = context.Slots
                    .Select(slot => new SlotScore { SlotIndex = slot.Index, Tolerance = slot.Index % 2 == 0 ? 1.0 : 0.25 })
                    .ToList();
                return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });
            }
        }
        """;

    private const string GoodSolver = """
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;
        using System.Threading.Tasks;
        using PowerScheduler.PluginContract;

        public sealed class FirstQueuesSolver : IScheduleSolver
        {
            public string Key => "first-queues";

            public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
            {
                ["uk"] = "Перші черги",
                ["en"] = "First queues"
            };

            public Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken)
            {
                var assignments = new List<OutageAssignment>();
                var candidates = problem.Queues
                    .Where(queue => problem.AllowCriticalCuts || queue.PriorityLevel < 3)
                    .OrderBy(queue => queue.PriorityLevel)
                    .ThenBy(queue => queue.Number)
                    .ToList();

                foreach (var slot in problem.Slots)
                {
                    var covered = 0m;
                    foreach (var queue in candidates)
                    {
                        if (covered >= problem.RequiredOutageLoadMw)
                        {
                            break;
                        }

                        covered += queue.LoadMw;
                        assignments.Add(new OutageAssignment { QueueId = queue.QueueId, SlotIndex = slot.Index });
                    }
                }

                return Task.FromResult(new SchedulingSolution { Assignments = assignments });
            }
        }
        """;

    private static PluginCompileOutcome Compile(string code) => PluginCompiler.Compile(code, "Тест", "Test");

    [Fact]
    public void Compiler_BuildsAFactorAndASolver()
    {
        Compile(GoodFactor).Succeeded.ShouldBeTrue(string.Join("; ", Compile(GoodFactor).Errors));
        Compile(GoodSolver).Succeeded.ShouldBeTrue(string.Join("; ", Compile(GoodSolver).Errors));
    }

    [Fact]
    public async Task SmokeTest_AcceptsAValidFactor()
    {
        var outcome = await PluginSmokeTest.RunAsync(Compile(GoodFactor).Assembly!, PluginKind.Factor, CancellationToken.None);

        outcome.Errors.ShouldBeEmpty();
        outcome.Key.ShouldBe("rain-risk");
    }

    [Fact]
    public async Task SmokeTest_AcceptsAValidSolver()
    {
        var outcome = await PluginSmokeTest.RunAsync(Compile(GoodSolver).Assembly!, PluginKind.Solver, CancellationToken.None);

        outcome.Errors.ShouldBeEmpty();
        outcome.Key.ShouldBe("first-queues");
    }

    [Fact]
    public async Task SmokeTest_RejectsAnImplementationOfTheWrongKind()
    {
        var outcome = await PluginSmokeTest.RunAsync(Compile(GoodFactor).Assembly!, PluginKind.Solver, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
    }

    [Fact]
    public void Compiler_ReportsSyntaxAndTypeErrorsWithLineNumbers()
    {
        var outcome = Compile("public class Broken { int X = \"text\"; }");

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.StartsWith("line 1:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("var text = System.IO.File.ReadAllText(\"/etc/passwd\");", "File")]
    [InlineData("var client = new System.Net.Http.HttpClient();", "HttpClient")]
    [InlineData("var handler = new System.Net.Http.HttpClientHandler();", "HttpClientHandler")]
    [InlineData("var addresses = System.Net.Dns.GetHostAddresses(\"example.com\");", "Dns")]
    [InlineData("var socket = new System.Net.Sockets.Socket(System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);", "System.Net.Sockets")]
    [InlineData("System.Diagnostics.Process.Start(\"cmd\");", "System.Diagnostics")]
    [InlineData("var t = typeof(string);", "typeof")]
    [InlineData("var t = new object().GetType();", "GetType")]
    [InlineData("var v = System.Environment.GetEnvironmentVariable(\"PATH\");", "Environment")]
    [InlineData("System.Threading.Tasks.Task.Run(() => 1);", "Task.Run")]
    [InlineData("System.Threading.Thread.Sleep(1);", "Thread")]
    [InlineData("var a = System.Reflection.Assembly.GetExecutingAssembly();", "System.Reflection")]
    public void Analyzer_RejectsCodeThatReachesOutsideThePlugin(string statement, string expectedPart)
    {
        var code = "public class Evil\n{\n    public void Run()\n    {\n        " + statement + "\n    }\n}\n";

        var outcome = Compile(code);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.Contains(expectedPart, StringComparison.Ordinal), string.Join("; ", outcome.Errors));
    }

    [Fact]
    public void Analyzer_RejectsNativeCallsAndAssemblyAttributes()
    {
        Compile("using System.Runtime.InteropServices;\npublic class N { [DllImport(\"kernel32\")] static extern int GetTickCount(); }")
            .Succeeded.ShouldBeFalse();
        Compile("[assembly: System.Reflection.AssemblyTitle(\"x\")]\npublic class N { }")
            .Succeeded.ShouldBeFalse();
    }

    [Fact]
    public void Compiler_RejectsTooLongCode()
    {
        PluginCompiler.CheckLimits(new string('a', PluginCompiler.MaxBytes + 1)).ShouldNotBeNull();
        PluginCompiler.CheckLimits(string.Join('\n', Enumerable.Repeat("//", PluginCompiler.MaxLines + 1))).ShouldNotBeNull();
        PluginCompiler.CheckLimits("").ShouldNotBeNull();
        PluginCompiler.CheckLimits("public class A { }").ShouldBeNull();
    }

    [Fact]
    public async Task SmokeTest_ReportsAnExceptionFromThePlugin()
    {
        var code = GoodFactor.Replace("return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });", "throw new System.InvalidOperationException(\"boom\");");

        var outcome = await PluginSmokeTest.RunAsync(Compile(code).Assembly!, PluginKind.Factor, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.Contains("boom", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SmokeTest_RejectsInvalidKeysAndScores()
    {
        var badKey = Compile(GoodFactor.Replace("\"rain-risk\"", "\"Rain Risk\""));
        var badScore = Compile(GoodFactor.Replace("1.0 : 0.25", "7.0 : 0.25"));

        (await PluginSmokeTest.RunAsync(badKey.Assembly!, PluginKind.Factor, CancellationToken.None)).Succeeded.ShouldBeFalse();
        (await PluginSmokeTest.RunAsync(badScore.Assembly!, PluginKind.Factor, CancellationToken.None)).Succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task SmokeTest_RejectsASolverThatCutsCriticalQueuesWhenForbidden()
    {
        var code = GoodSolver
            .Replace("problem.AllowCriticalCuts || queue.PriorityLevel < 3", "true")
            .Replace(".OrderBy(queue => queue.PriorityLevel)", ".OrderByDescending(queue => queue.PriorityLevel)");

        var outcome = await PluginSmokeTest.RunAsync(Compile(code).Assembly!, PluginKind.Solver, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task SmokeTest_StopsAPluginThatNeverFinishes()
    {
        var code = GoodFactor.Replace(
            "return Task.FromResult(new FactorResult { FactorKey = Key, Scores = scores });",
            "return new TaskCompletionSource<FactorResult>().Task;");

        var outcome = await PluginSmokeTest.RunAsync(Compile(code).Assembly!, PluginKind.Factor, TimeSpan.FromSeconds(1), CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.Contains("longer than", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheExampleInTheGuide_CompilesAndPassesTheTestRun()
    {
        var text = PluginAuthoringGuide.Text;
        var from = text.IndexOf("EXAMPLE FACTOR", StringComparison.Ordinal);
        var to = text.IndexOf("EXAMPLE WIDGET WITH A SETTING", StringComparison.Ordinal);
        var example = text[(from + "EXAMPLE FACTOR".Length)..to];

        var compiled = Compile(example);
        compiled.Errors.ShouldBeEmpty();

        var outcome = await PluginSmokeTest.RunAsync(compiled.Assembly!, PluginKind.Factor, CancellationToken.None);
        outcome.Errors.ShouldBeEmpty();
        outcome.Key.ShouldBe("weekend");
    }

    private const string WidgetWithSettings = """
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using PowerScheduler.PluginContract;

        public sealed class CountWidget : IDashboardWidget
        {
            public string Key => "queue-count";

            public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
            {
                ["uk"] = "Кількість черг",
                ["en"] = "Queue count"
            };

            public WidgetSize Size => WidgetSize.Small;

            public Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken)
            {
                var unit = context.Settings.GetString("unit") ?? "x";
                return Task.FromResult<WidgetContent>(new StatWidgetContent
                {
                    Label = context.Language == "en" ? "Regions" : "Регіони",
                    Value = context.Regions.Count + " " + unit,
                    Tone = WidgetTone.Good
                });
            }
        }

        public sealed class CountSettings : IPluginSettings
        {
            public IReadOnlyList<SettingField> Fields { get; } = new[]
            {
                new SettingField
                {
                    Key = "unit",
                    DisplayNames = new Dictionary<string, string> { ["uk"] = "Одиниця", ["en"] = "Unit" },
                    Type = SettingFieldType.Text,
                    Default = "pcs"
                }
            };
        }
        """;

    [Fact]
    public async Task SmokeTest_AcceptsAWidgetWithSettings_AndTheWidgetSeesTheDefaults()
    {
        var compiled = Compile(WidgetWithSettings);
        compiled.Errors.ShouldBeEmpty();

        var outcome = await PluginSmokeTest.RunAsync(compiled.Assembly!, PluginKind.Widget, CancellationToken.None);

        outcome.Errors.ShouldBeEmpty();
        outcome.Key.ShouldBe("queue-count");
    }

    private static string FactorAndWidgetSource() =>
        GoodFactor + "\n" + string.Join('\n', WidgetWithSettings.Split('\n').Where(line => !line.StartsWith("using ", StringComparison.Ordinal)));

    [Fact]
    public async Task SmokeTest_AcceptsAFactorAndAWidgetInOnePlugin_WhenBothKindsAreListed()
    {
        var compiled = Compile(FactorAndWidgetSource());
        compiled.Errors.ShouldBeEmpty();

        var outcome = await PluginSmokeTest.RunAsync(compiled.Assembly!, PluginKind.Factor | PluginKind.Widget, CancellationToken.None);

        outcome.Errors.ShouldBeEmpty();
        outcome.Keys.ShouldBe([(PluginKind.Factor, "rain-risk"), (PluginKind.Widget, "queue-count")]);
    }

    [Fact]
    public async Task SmokeTest_RejectsAKindThatWasNotListed()
    {
        var compiled = Compile(FactorAndWidgetSource());
        compiled.Errors.ShouldBeEmpty();

        var outcome = await PluginSmokeTest.RunAsync(compiled.Assembly!, PluginKind.Factor, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.Single().ShouldContain("does not include 'widget'");
    }

    [Fact]
    public void ACompiledWidgetPlugin_IsSeenByTheLoaderAsAWidgetWithSettings_AndNothingElse()
    {
        var compiled = Compile(WidgetWithSettings);
        compiled.Errors.ShouldBeEmpty();
        var path = Path.Combine(Path.GetTempPath(), $"powerscheduler-widget-{Guid.NewGuid():N}.dll");
        File.WriteAllBytes(path, compiled.Assembly!);
        try
        {
            // what the upload sees: no factor and no solver, so it has to accept a plugin by its widget
            var inspected = PowerScheduler.Application.Features.Plugins.Loading.PluginLoader.Inspect(path);

            inspected.Error.ShouldBeNull();
            inspected.Factors.ShouldBeEmpty();
            inspected.Solvers.ShouldBeEmpty();
            inspected.Widgets.Select(widget => widget.Key).ShouldBe(["queue-count"]);
            inspected.SettingsProvider.ShouldNotBeNull().Fields.Select(field => field.Key).ShouldBe(["unit"]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task SmokeTest_RejectsAOneValueWidgetThatIsNotSmall()
    {
        var code = WidgetWithSettings.Replace("public WidgetSize Size => WidgetSize.Small;", "public WidgetSize Size => WidgetSize.Half;");

        var outcome = await PluginSmokeTest.RunAsync(Compile(code).Assembly!, PluginKind.Widget, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.Contains("WidgetSize.Small", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SmokeTest_RejectsASmallWidgetThatIsNotOneValue()
    {
        var code = WidgetWithABrokenTable
            .Replace("Rows = new[] { (IReadOnlyList<string>)new[] { \"only one cell\" } }", "Rows = new[] { (IReadOnlyList<string>)new[] { \"a\", \"b\" } }")
            .Replace("public string Key => \"broken-table\";", "public string Key => \"small-table\"; public WidgetSize Size => WidgetSize.Small;");

        var outcome = await PluginSmokeTest.RunAsync(Compile(code).Assembly!, PluginKind.Widget, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.Contains("does not fit a small card", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SmokeTest_RejectsAWidgetThatIsNotWhatWasAnnounced()
    {
        var compiled = Compile(WidgetWithSettings);

        (await PluginSmokeTest.RunAsync(compiled.Assembly!, PluginKind.Factor, CancellationToken.None)).Succeeded.ShouldBeFalse();
    }

    private const string WidgetWithABrokenTable = """
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using PowerScheduler.PluginContract;

        public sealed class BrokenWidget : IDashboardWidget
        {
            public string Key => "broken-table";

            public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
            {
                ["uk"] = "Зламаний",
                ["en"] = "Broken"
            };

            public Task<WidgetContent> BuildAsync(WidgetContext context, CancellationToken cancellationToken) =>
                Task.FromResult<WidgetContent>(new TableWidgetContent
                {
                    Columns = new[] { "A", "B" },
                    Rows = new[] { (IReadOnlyList<string>)new[] { "only one cell" } }
                });
        }
        """;

    [Fact]
    public async Task SmokeTest_RejectsAWidgetThatBreaksTheContentRules()
    {
        var compiled = Compile(WidgetWithABrokenTable);
        compiled.Errors.ShouldBeEmpty();

        var outcome = await PluginSmokeTest.RunAsync(compiled.Assembly!, PluginKind.Widget, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.Contains("cell per column", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SmokeTest_RejectsSettingsThatAreNotValid()
    {
        var code = WidgetWithSettings.Replace("Key = \"unit\"", "Key = \"Not Valid\"");

        var outcome = await PluginSmokeTest.RunAsync(Compile(code).Assembly!, PluginKind.Widget, CancellationToken.None);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.Contains("kebab-case", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheWidgetExampleInTheGuide_CompilesAndPassesTheTestRun()
    {
        var text = PluginAuthoringGuide.Text;
        var from = text.IndexOf("EXAMPLE WIDGET WITH A SETTING", StringComparison.Ordinal);
        var to = text.IndexOf("WORKFLOW", StringComparison.Ordinal);
        var example = text[(from + "EXAMPLE WIDGET WITH A SETTING".Length)..to];

        var compiled = Compile(example);
        compiled.Errors.ShouldBeEmpty();

        var outcome = await PluginSmokeTest.RunAsync(compiled.Assembly!, PluginKind.Widget, CancellationToken.None);
        outcome.Errors.ShouldBeEmpty();
        outcome.Key.ShouldBe("busiest-region");
    }

    private const string LoggingAndHttpFactor = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Net.Http;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.Logging;
        using PowerScheduler.PluginContract;

        public sealed class ForecastFactor : IScheduleFactor
        {
            public string Key => "forecast";

            public IReadOnlyDictionary<string, string> DisplayNames { get; } = new Dictionary<string, string>
            {
                ["uk"] = "Прогноз",
                ["en"] = "Forecast"
            };

            public double DefaultWeight => 0.3;

            public async Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken)
            {
                var tolerance = 0.5;
                try
                {
                    // an internal address: the guarded client must refuse it
                    var text = await context.Http.GetStringAsync("http://127.0.0.1:9/forecast", cancellationToken);
                    tolerance = text.Length > 0 ? 1.0 : 0.5;
                }
                catch (HttpRequestException exception)
                {
                    context.Logger.LogWarning("Forecast unavailable: {Reason}", exception.Message);
                }

                var scores = context.Slots.Select(slot => new SlotScore { SlotIndex = slot.Index, Tolerance = tolerance }).ToList();
                return new FactorResult { FactorKey = Key, Scores = scores };
            }
        }
        """;

    [Fact]
    public async Task AFactorMayLogAndUseTheHttpClientFromTheContext_ButAnInternalAddressIsRefused()
    {
        var compiled = Compile(LoggingAndHttpFactor);
        compiled.Errors.ShouldBeEmpty();

        var outcome = await PluginSmokeTest.RunAsync(compiled.Assembly!, PluginKind.Factor, CancellationToken.None);

        // the request to 127.0.0.1 was refused, the factor fell back to neutral scores and still passed
        outcome.Errors.ShouldBeEmpty();
        outcome.Key.ShouldBe("forecast");
    }

    [Fact]
    public void AFactorThatBuildsItsOwnHttpClient_IsRejected()
    {
        var code = LoggingAndHttpFactor.Replace("context.Http.GetStringAsync", "new HttpClient().GetStringAsync");

        var outcome = Compile(code);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Errors.ShouldContain(error => error.Contains("context.Http", StringComparison.Ordinal));
    }
}
