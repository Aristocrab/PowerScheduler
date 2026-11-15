using System.Reflection;
using System.Runtime.CompilerServices;
using PowerScheduler.Application;
using PowerScheduler.PluginContract;
using PowerScheduler.WebApi.Controllers;
using Shouldly;

namespace PowerScheduler.Tests;

public sealed class AsyncConventionTests
{
    private static readonly Assembly[] Assemblies =
    [
        typeof(ApplicationAssemblyMarker).Assembly,
        typeof(PluginContractAssemblyMarker).Assembly,
        typeof(AuthController).Assembly
    ];

    private static bool ReturnsTask(MethodInfo method) =>
        method.ReturnType == typeof(Task)
        || method.ReturnType == typeof(ValueTask)
        || (method.ReturnType.IsGenericType
            && (method.ReturnType.GetGenericTypeDefinition() == typeof(Task<>)
                || method.ReturnType.GetGenericTypeDefinition() == typeof(ValueTask<>)));

    private static IEnumerable<MethodInfo> AsyncMethods() =>
        Assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t.GetCustomAttribute<CompilerGeneratedAttribute>() is null && t.IsPublic)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<CompilerGeneratedAttribute>() is null && ReturnsTask(m));

    // Signatures fixed by ASP.NET Core interfaces (IAsyncActionFilter, IModelBinder); they read the token from HttpContext.
    private static readonly HashSet<string> FrameworkSignatures =
    [
        "FluentValidationActionFilter.OnActionExecutionAsync",
        "NodaTimeModelBinder`1.BindModelAsync"
    ];

    private static string Name(MethodInfo method) => $"{method.DeclaringType?.Name}.{method.Name}";

    [Fact]
    public void AsyncMethods_AreFound()
    {
        AsyncMethods().Count().ShouldBeGreaterThan(40);
    }

    [Fact]
    public void AsyncMethods_EndWithAsync()
    {
        AsyncMethods().Where(m => !m.Name.EndsWith("Async", StringComparison.Ordinal)).Select(Name).ShouldBeEmpty();
    }

    [Fact]
    public void AsyncMethods_TakeCancellationTokenLast()
    {
        AsyncMethods()
            .Where(m => m.GetParameters().LastOrDefault()?.ParameterType != typeof(CancellationToken))
            .Select(Name)
            .Where(name => !FrameworkSignatures.Contains(name))
            .ShouldBeEmpty();
    }
}
