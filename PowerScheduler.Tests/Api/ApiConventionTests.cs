using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using PowerScheduler.Application.Features.Calculations.Solvers;
using PowerScheduler.Domain.Enums;
using PowerScheduler.PluginContract;
using PowerScheduler.WebApi.Controllers;
using Shouldly;

namespace PowerScheduler.Tests.Api;

public sealed class ApiConventionTests
{
    private static readonly Type[] Controllers = typeof(AuthController).Assembly
        .GetTypes()
        .Where(t => t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
        .ToArray();

    private static IEnumerable<MethodInfo> Actions(Type controller) =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any());

    private static bool IsWrite(MethodInfo action) =>
        action.GetCustomAttributes<HttpMethodAttribute>()
            .SelectMany(a => a.HttpMethods)
            .Any(method => method is "POST" or "PUT" or "PATCH" or "DELETE");

    [Fact]
    public void Controllers_AreApiControllersWithRoutes()
    {
        Controllers.ShouldNotBeEmpty();

        foreach (var controller in Controllers)
        {
            controller.GetCustomAttribute<ApiControllerAttribute>().ShouldNotBeNull(controller.Name);
            controller.GetCustomAttribute<RouteAttribute>()?.Template.ShouldBe("api/[controller]", controller.Name);
        }
    }

    [Fact]
    public void WriteEndpoints_RequireAuthorization_ExceptLoginAndRefresh()
    {
        var unprotected = Controllers
            .Where(c => c != typeof(AuthController))
            .SelectMany(c => Actions(c).Where(IsWrite).Select(a => (Controller: c, Action: a)))
            .Where(x => x.Controller.GetCustomAttribute<AuthorizeAttribute>() is null
                        && x.Action.GetCustomAttribute<AuthorizeAttribute>() is null)
            .Select(x => $"{x.Controller.Name}.{x.Action.Name}")
            .ToList();

        unprotected.ShouldBeEmpty();
    }

    [Fact]
    public void ReadEndpoints_AreAnonymous_ExceptAdminOnlyControllers()
    {
        var adminOnly = new[] { typeof(PluginsController), typeof(UsersController) };

        var protectedReads = Controllers
            .Where(c => !adminOnly.Contains(c))
            .SelectMany(c => Actions(c).Where(a => !IsWrite(a)).Select(a => (Controller: c, Action: a)))
            .Where(x => x.Controller.GetCustomAttribute<AuthorizeAttribute>() is not null
                        || x.Action.GetCustomAttribute<AuthorizeAttribute>() is not null)
            .Select(x => $"{x.Controller.Name}.{x.Action.Name}")
            .ToList();

        protectedReads.ShouldBeEmpty();
    }

    [Fact]
    public void PluginsController_IsAdminOnly()
    {
        var authorize = typeof(PluginsController).GetCustomAttribute<AuthorizeAttribute>();

        authorize.ShouldNotBeNull();
        authorize.Roles.ShouldBe(nameof(UserRole.Admin));
    }

    [Fact]
    public void CalculationsController_CreateAllowsModeratorsAndAdmins()
    {
        var create = typeof(CalculationsController).GetMethod(nameof(CalculationsController.CreateAsync))!;

        var authorize = create.GetCustomAttribute<AuthorizeAttribute>();

        authorize.ShouldNotBeNull();
        authorize.Roles.ShouldBe(nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin));
    }

    [Fact]
    public void ActionsAreAsyncAndTakeCancellationTokenLast()
    {
        foreach (var action in Controllers.SelectMany(Actions))
        {
            action.Name.ShouldEndWith("Async", Case.Sensitive);
            action.GetParameters().Last().ParameterType.ShouldBe(typeof(CancellationToken), $"{action.DeclaringType?.Name}.{action.Name}");
        }
    }

    [Fact]
    public void BuiltInSolvers_HaveUniqueKebabCaseKeys()
    {
        var solvers = typeof(WeightedGreedySolver).Assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IScheduleSolver).IsAssignableFrom(t))
            .Select(t => Activator.CreateInstance(t))
            .OfType<IScheduleSolver>()
            .ToList();

        solvers.Count.ShouldBeGreaterThanOrEqualTo(2);
        solvers.Select(s => s.Key).ShouldAllBe(key => PluginKey.IsValid(key));
        solvers.Select(s => s.Key).Distinct().Count().ShouldBe(solvers.Count);
    }
}
