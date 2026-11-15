using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NodaTime;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.PluginAuthoring;

public sealed class PluginCompileOutcome
{
    /// <summary>
    /// The compiled DLL; null when there are errors.
    /// </summary>
    public byte[]? Assembly { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool Succeeded => Assembly is not null && Errors.Count == 0;
}

/// <summary>
/// Compiles the C# source of one plugin into a DLL with Roslyn, only against the contract, NodaTime and the
/// basic libraries, and runs <see cref="PluginSourceAnalyzer"/> over it. Nothing is executed here.
/// </summary>
public static class PluginCompiler
{
    public const int MaxLines = 200;
    public const int MaxBytes = 20_000;
    private const int MaxReportedErrors = 10;

    private static readonly HashSet<string> TrustedPlatformReferences = new(StringComparer.OrdinalIgnoreCase)
    {
        "System.Private.CoreLib",
        "System.Runtime",
        "System.Collections",
        "System.Linq",
        "System.Threading.Tasks",
        "System.Memory",
        "System.Net.Http",
        "System.Net.Primitives",
        "System.Private.Uri",
        "System.Text.Json",
        "System.Text.Encodings.Web",
        "netstandard"
    };

    private static readonly Lazy<IReadOnlyList<MetadataReference>> References = new(BuildReferences);

    public static PluginCompileOutcome Compile(string code, string nameUk, string nameEn)
    {
        var limitError = CheckLimits(code);
        if (limitError is not null)
        {
            return new PluginCompileOutcome { Errors = [limitError] };
        }

        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var source = CSharpSyntaxTree.ParseText(code, parseOptions);
        var names = CSharpSyntaxTree.ParseText(
            $"[assembly: global::PowerScheduler.PluginContract.PluginDisplayName({SymbolDisplay.FormatLiteral(nameUk, quote: true)}, {SymbolDisplay.FormatLiteral(nameEn, quote: true)})]",
            parseOptions);

        var compilation = CSharpCompilation.Create(
            "AiPlugin_" + Guid.NewGuid().ToString("N"),
            [source, names],
            References.Value,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                optimizationLevel: OptimizationLevel.Release,
                nullableContextOptions: NullableContextOptions.Enable,
                allowUnsafe: false,
                deterministic: true));

        var errors = compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(Describe)
            .ToList();
        if (errors.Count > 0)
        {
            return new PluginCompileOutcome { Errors = [.. errors.Take(MaxReportedErrors)] };
        }

        var problems = PluginSourceAnalyzer.Analyze(source, compilation.GetSemanticModel(source), compilation.Assembly);
        if (problems.Count > 0)
        {
            return new PluginCompileOutcome { Errors = [.. problems.Take(MaxReportedErrors)] };
        }

        using var stream = new MemoryStream();
        var emitted = compilation.Emit(stream);
        return emitted.Success
            ? new PluginCompileOutcome { Assembly = stream.ToArray() }
            : new PluginCompileOutcome { Errors = [.. emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(Describe).Take(MaxReportedErrors)] };
    }

    public static string? CheckLimits(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return "The code is empty.";
        }

        if (Encoding.UTF8.GetByteCount(code) > MaxBytes)
        {
            return $"The code is longer than {MaxBytes} bytes.";
        }

        return code.Split('\n').Length > MaxLines ? $"The code has more than {MaxLines} lines." : null;
    }

    private static string Describe(Diagnostic diagnostic)
    {
        var line = diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1;
        return $"line {line}: {diagnostic.GetMessage()} ({diagnostic.Id})";
    }

    private static IReadOnlyList<MetadataReference> BuildReferences()
    {
        var platform = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(path => TrustedPlatformReferences.Contains(Path.GetFileNameWithoutExtension(path)))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path));

        return
        [
            .. platform,
            MetadataReference.CreateFromFile(typeof(Instant).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(IScheduleFactor).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(ILogger).Assembly.Location)
        ];
    }
}
