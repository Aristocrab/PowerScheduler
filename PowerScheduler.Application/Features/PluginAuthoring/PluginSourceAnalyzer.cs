using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PowerScheduler.Application.Features.PluginAuthoring;

/// <summary>
/// Looks for the obvious ways a plugin written by the AI could reach outside its job (files, network,
/// processes, reflection, native code) before it is compiled into a DLL. This is a filter, not a sandbox: the
/// real protection is that an admin reads the code before confirming it.
/// </summary>
public static class PluginSourceAnalyzer
{
    /// <summary>
    /// The only namespaces plugin code may use (plus <c>NodaTime</c> and its sub-namespaces).
    /// </summary>
    public static readonly IReadOnlyList<string> AllowedNamespaces =
    [
        "System",
        "System.Collections",
        "System.Collections.Generic",
        "System.Linq",
        "System.Globalization",
        "System.Text",
        "System.Threading",
        "System.Threading.Tasks",
        "System.Text.Json",
        "System.Text.Json.Nodes",
        "System.Net.Http.Json",
        "Microsoft.Extensions.Logging",
        "PowerScheduler.PluginContract"
    ];

    /// <summary>
    /// Namespaces of which only these types may be used: HTTP goes through <c>FactorContext.Http</c> and its
    /// request and response types, never through handlers, sockets or DNS.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, HashSet<string>> AllowedTypesInNamespace = new Dictionary<string, HashSet<string>>
    {
        ["System.Net.Http"] = ["HttpClient", "HttpRequestMessage", "HttpResponseMessage", "HttpMethod", "HttpContent", "StringContent", "HttpRequestException"],
        ["System.Net"] = ["HttpStatusCode"]
    };

    /// <summary>
    /// Types that are inside an allowed namespace but still give access to the machine or to reflection.
    /// </summary>
    private static readonly HashSet<string> BannedTypes =
    [
        "System.Type",
        "System.Activator",
        "System.Environment",
        "System.AppDomain",
        "System.GC",
        "System.Console",
        "System.IntPtr",
        "System.UIntPtr",
        "System.Threading.Thread",
        "System.Threading.ThreadPool",
        "System.Threading.Timer",
        "System.Threading.Tasks.Parallel",
        "System.Threading.Tasks.TaskFactory"
    ];

    public static IReadOnlyList<string> Analyze(SyntaxTree tree, SemanticModel model, IAssemblySymbol ownAssembly)
    {
        var problems = new List<string>();
        var root = tree.GetRoot();

        foreach (var node in root.DescendantNodes())
        {
            var line = tree.GetLineSpan(node.Span).StartLinePosition.Line + 1;

            switch (node)
            {
                case TypeOfExpressionSyntax:
                    problems.Add($"line {line}: typeof is not allowed in plugins.");
                    break;
                case AttributeListSyntax { Target: not null } list when list.Target.Identifier.Text is "assembly" or "module":
                    problems.Add($"line {line}: assembly and module attributes are added by the system, not by the plugin.");
                    break;
                case BaseObjectCreationExpressionSyntax creation when IsHttpClient(model.GetTypeInfo(creation).Type):
                    problems.Add($"line {line}: do not create an HttpClient; use the one in context.Http.");
                    break;
                case SimpleNameSyntax name:
                    CheckName(name, model, ownAssembly, line, problems);
                    break;
            }

            if (node is MemberDeclarationSyntax member && member.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ExternKeyword)))
            {
                problems.Add($"line {line}: extern members are not allowed in plugins.");
            }
        }

        return [.. problems.Distinct()];
    }

    private static void CheckName(SimpleNameSyntax name, SemanticModel model, IAssemblySymbol ownAssembly, int line, List<string> problems)
    {
        var info = model.GetSymbolInfo(name);
        var symbol = info.Symbol ?? info.CandidateSymbols.FirstOrDefault();
        if (symbol is null or INamespaceSymbol)
        {
            return;
        }

        var type = (symbol as INamedTypeSymbol ?? symbol.ContainingType)?.OriginalDefinition;
        if (type is null || SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, ownAssembly))
        {
            return;
        }

        while (type.ContainingType is not null)
        {
            type = type.ContainingType;
        }

        var ns = type.ContainingNamespace.ToDisplayString();
        var fullName = $"{ns}.{type.Name}";

        if (AllowedTypesInNamespace.TryGetValue(ns, out var allowedTypes))
        {
            if (!allowedTypes.Contains(type.Name))
            {
                problems.Add($"line {line}: '{type.Name}' from {ns} is not allowed in plugins.");
            }
        }
        else if (!IsAllowedNamespace(ns))
        {
            problems.Add($"line {line}: '{type.Name}' from {ns} is not allowed in plugins.");
        }
        else if (BannedTypes.Contains(fullName))
        {
            problems.Add($"line {line}: '{type.Name}' is not allowed in plugins.");
        }
        else if (symbol is IMethodSymbol { Name: "GetType" })
        {
            problems.Add($"line {line}: GetType is not allowed in plugins.");
        }
        else if (fullName == "System.Threading.Tasks.Task" && symbol.Name is "Run" or "Factory")
        {
            problems.Add($"line {line}: Task.{symbol.Name} is not allowed in plugins.");
        }
    }

    private static bool IsHttpClient(ITypeSymbol? type) =>
        type is { Name: "HttpClient" } && type.ContainingNamespace.ToDisplayString() == "System.Net.Http";

    private static bool IsAllowedNamespace(string ns) =>
        AllowedNamespaces.Contains(ns) || ns == "NodaTime" || ns.StartsWith("NodaTime.", StringComparison.Ordinal);
}
