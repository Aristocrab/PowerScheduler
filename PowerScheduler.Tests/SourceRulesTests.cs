using System.Text.RegularExpressions;
using Shouldly;

namespace PowerScheduler.Tests;

/// <summary>
/// Deterministic checks for the syntactic rules in AGENTS.md that the compiler and analyzers do not cover.
/// Namespaces and DateTime are enforced at build time (.editorconfig, BannedSymbols.txt).
/// </summary>
public sealed partial class SourceRulesTests
{
    private static readonly string[] ProductionProjects =
    [
        "PowerScheduler.Domain",
        "PowerScheduler.Application",
        "PowerScheduler.PluginContract",
        "PowerScheduler.WebApi"
    ];

    private static readonly string[] AllProjects = [.. ProductionProjects, "PowerScheduler.Tests"];

    private static readonly string SolutionRoot = FindSolutionRoot();

    [GeneratedRegex(@"\brecord\s+(class\s+|struct\s+)?[A-Za-z_]\w*\s*[(<{:;]")]
    private static partial Regex RecordDeclaration();

    [GeneratedRegex(@"\b(class|struct)\s+[A-Za-z_]\w*(<[^>()]*>)?\s*\(")]
    private static partial Regex PrimaryConstructor();

    [GeneratedRegex(@"[\w\)\]]!(?=[\.\)\],;\s]|$)")]
    private static partial Regex NullForgiving();

    [GeneratedRegex(@"""(?:[^""\\]|\\.)*""")]
    private static partial Regex StringLiteral();

    private static string FindSolutionRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PowerScheduler.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("PowerScheduler.slnx was not found.");
    }

    private static IEnumerable<(string Path, int Line, string Code)> CodeLines(IEnumerable<string> projects)
    {
        foreach (var project in projects)
        {
            var files = Directory.EnumerateFiles(Path.Combine(SolutionRoot, project), "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                               && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                               && !file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}")
                               && file != Path.Combine(SolutionRoot, "PowerScheduler.Tests", "SourceRulesTests.cs"));

            foreach (var file in files)
            {
                var relative = Path.GetRelativePath(SolutionRoot, file);
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    var code = StringLiteral().Replace(lines[i], "\"\"");
                    var comment = code.IndexOf("//", StringComparison.Ordinal);
                    yield return (relative, i + 1, comment >= 0 ? code[..comment] : code);
                }
            }
        }
    }

    private static List<string> Violations(
        IEnumerable<string> projects,
        Regex pattern,
        Func<string, bool>? allowed = null) =>
        CodeLines(projects)
            .Where(line => pattern.IsMatch(line.Code) && (allowed is null || !allowed(line.Code)))
            .Select(line => $"{line.Path}:{line.Line}: {line.Code.Trim()}")
            .ToList();

    [Fact]
    public void SourceScan_FindsTheProjects()
    {
        CodeLines(AllProjects).Count().ShouldBeGreaterThan(1000);
    }

    [Fact]
    public void ProductionCode_AvoidsNullForgivingOperator_ExceptEfInitializers()
    {
        // `= null!;` is the EF Core idiom for a required navigation that the private constructor cannot set.
        Violations(ProductionProjects, NullForgiving(), code => code.Contains("= null!;", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void Code_DoesNotDeclareRecords()
    {
        Violations(AllProjects, RecordDeclaration()).ShouldBeEmpty();
    }

    [Fact]
    public void Code_DoesNotUsePrimaryConstructors()
    {
        Violations(AllProjects, PrimaryConstructor()).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("public sealed record Point(int X);", true)]
    [InlineData("public record struct Point(int X);", true)]
    [InlineData("var record = 1;", false)]
    [InlineData("public sealed class Recorder { }", false)]
    public void RecordPattern_Detects(string code, bool expected)
    {
        RecordDeclaration().IsMatch(code).ShouldBe(expected);
    }

    [Theory]
    [InlineData("public sealed class Service(IClock clock)", true)]
    [InlineData("public struct Pair<T>(T a)", true)]
    [InlineData("public sealed class Service : IService", false)]
    [InlineData("var x = new Service(clock);", false)]
    public void PrimaryConstructorPattern_Detects(string code, bool expected)
    {
        PrimaryConstructor().IsMatch(code).ShouldBe(expected);
    }

    [Theory]
    [InlineData("var a = b!.C;", true)]
    [InlineData("var a = Get()!;", true)]
    [InlineData("if (a != b) { }", false)]
    [InlineData("if (!a) { }", false)]
    [InlineData("var x = a && !b;", false)]
    public void NullForgivingPattern_Detects(string code, bool expected)
    {
        NullForgiving().IsMatch(code).ShouldBe(expected);
    }
}
