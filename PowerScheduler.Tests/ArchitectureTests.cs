using NetArchTest.Rules;
using PowerScheduler.Application;
using PowerScheduler.Domain;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests;

public sealed class ArchitectureTests
{
    private const string SolutionPrefix = "PowerScheduler";

    [Fact]
    public void Domain_ShouldNotDependOnOtherSolutionProjects()
    {
        var result = Types.InAssembly(typeof(DomainAssemblyMarker).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                $"{SolutionPrefix}.Application",
                $"{SolutionPrefix}.WebApi",
                $"{SolutionPrefix}.PluginContract",
                $"{SolutionPrefix}.ServiceDefaults")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void Application_ShouldNotDependOnWebApi()
    {
        var result = Types.InAssembly(typeof(ApplicationAssemblyMarker).Assembly)
            .ShouldNot()
            .HaveDependencyOn($"{SolutionPrefix}.WebApi")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void PluginContract_ShouldNotDependOnOtherSolutionProjects()
    {
        var result = Types.InAssembly(typeof(PluginContractAssemblyMarker).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                $"{SolutionPrefix}.Domain",
                $"{SolutionPrefix}.Application",
                $"{SolutionPrefix}.WebApi",
                $"{SolutionPrefix}.ServiceDefaults")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void DomainEntities_ShouldBeSealed()
    {
        var result = Types.InAssembly(typeof(DomainAssemblyMarker).Assembly)
            .That()
            .ResideInNamespace($"{SolutionPrefix}.Domain.Entities")
            .And()
            .AreClasses()
            .And()
            .AreNotAbstract()
            .Should()
            .BeSealed()
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }
}
