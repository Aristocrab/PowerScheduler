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
            // The chat is open to everyone; its tools check the role of the caller themselves.
            .Where(c => c != typeof(AuthController) && c != typeof(ChatController))
            .SelectMany(c => Actions(c).Where(IsWrite).Select(a => (Controller: c, Action: a)))
            .Where(x => x.Controller.GetCustomAttribute<AuthorizeAttribute>() is null
                        && x.Action.GetCustomAttribute<AuthorizeAttribute>() is null)
            .Select(x => $"{x.Controller.Name}.{x.Action.Name}")
            .ToList();

        unprotected.ShouldBeEmpty();
    }

    [Fact]
    public void ReadEndpoints_AreAnonymous_ExceptProtectedControllers()
    {
        var adminOnly = new[]
        {
            typeof(PluginsController),
            typeof(UsersController),
            typeof(CapacityController),
            typeof(SettingsController),
            typeof(PluginSettingsController)
        };

        var protectedReads = Controllers
            .Where(c => !adminOnly.Contains(c))
            .SelectMany(c => Actions(c).Where(a => !IsWrite(a)).Select(a => (Controller: c, Action: a)))
            .Where(x => x.Controller.GetCustomAttribute<AuthorizeAttribute>() is not null
                        || x.Action.GetCustomAttribute<AuthorizeAttribute>() is not null)
            .Select(x => $"{x.Controller.Name}.{x.Action.Name}")
            .ToList();

        protectedReads.ShouldBeEmpty();
    }

    private const string ModeratorRoles = nameof(UserRole.Moderator) + "," + nameof(UserRole.Admin);

    [Fact]
    public void PluginsController_ReadsAllowModeratorsButManagementIsAdminOnly()
    {
        typeof(PluginsController).GetCustomAttribute<AuthorizeAttribute>().ShouldBeNull();

        foreach (var action in Actions(typeof(PluginsController)))
        {
            var roles = action.GetCustomAttribute<AuthorizeAttribute>()?.Roles;
            roles.ShouldBe(IsWrite(action) ? nameof(UserRole.Admin) : ModeratorRoles, action.Name);
        }
    }

    [Fact]
    public void CalculationsAndRegions_AreReadOnly()
    {
        foreach (var controller in new[] { typeof(CalculationsController), typeof(RegionsController) })
        {
            Actions(controller).Where(IsWrite).ShouldBeEmpty(controller.Name);
        }
    }

    [Fact]
    public void Schedules_CanOnlyBeGeneratedByModeratorsAndAdmins_NeverEdited()
    {
        var writes = Actions(typeof(SchedulesController)).Where(IsWrite).ToList();

        writes.Select(a => a.Name).ShouldBe([nameof(SchedulesController.GenerateAsync)]);
        writes.Single().GetCustomAttribute<AuthorizeAttribute>()!.Roles.ShouldBe(ModeratorRoles);
    }

    [Fact]
    public void ModeratorEndpoints_AllowModeratorsAndAdmins()
    {
        var selectAlgorithm = typeof(AlgorithmsController).GetMethod(nameof(AlgorithmsController.SelectActiveAsync))!;
        var capacity = typeof(CapacityController).GetCustomAttribute<AuthorizeAttribute>();

        selectAlgorithm.GetCustomAttribute<AuthorizeAttribute>()!.Roles.ShouldBe(ModeratorRoles);
        capacity.ShouldNotBeNull();
        capacity.Roles.ShouldBe(ModeratorRoles);
    }

    [Fact]
    public void Settings_GenerationIsEditableByModeratorsAndTheAiConnectionByAdminsOnly()
    {
        var read = typeof(SettingsController).GetMethod(nameof(SettingsController.GetAsync))!;
        var generation = typeof(SettingsController).GetMethod(nameof(SettingsController.UpdateGenerationAsync))!;
        var ai = typeof(SettingsController).GetMethod(nameof(SettingsController.UpdateAiAsync))!;

        read.GetCustomAttribute<AuthorizeAttribute>()!.Roles.ShouldBe(ModeratorRoles);
        generation.GetCustomAttribute<AuthorizeAttribute>()!.Roles.ShouldBe(ModeratorRoles);
        ai.GetCustomAttribute<AuthorizeAttribute>()!.Roles.ShouldBe(nameof(UserRole.Admin));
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

    [Fact]
    public void Settings_GenerationReset_IsForModeratorsAndAdmins()
    {
        var reset = typeof(SettingsController).GetMethod(nameof(SettingsController.ResetGenerationAsync))!;

        reset.GetCustomAttribute<AuthorizeAttribute>()!.Roles.ShouldBe(ModeratorRoles);
        reset.GetCustomAttributes<HttpMethodAttribute>().SelectMany(a => a.HttpMethods).ShouldBe(["POST"]);
    }

    [Fact]
    public void PluginSettingsController_StaffReadAndOnlyAdminsWrite()
    {
        var read = typeof(PluginSettingsController).GetMethod(nameof(PluginSettingsController.GetAsync));
        var write = typeof(PluginSettingsController).GetMethod(nameof(PluginSettingsController.UpdateAsync));

        read.ShouldNotBeNull().GetCustomAttribute<AuthorizeAttribute>().ShouldNotBeNull().Roles.ShouldBe("Moderator,Admin");
        write.ShouldNotBeNull().GetCustomAttribute<AuthorizeAttribute>().ShouldNotBeNull().Roles.ShouldBe("Admin");
    }

    [Fact]
    public void WidgetsController_IsOpenToEveryone()
    {
        typeof(WidgetsController).GetCustomAttribute<AuthorizeAttribute>().ShouldBeNull();
        foreach (var action in Actions(typeof(WidgetsController)))
        {
            action.GetCustomAttribute<AuthorizeAttribute>().ShouldBeNull(action.Name);
        }
    }
}
