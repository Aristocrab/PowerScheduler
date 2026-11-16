using Mapster;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using PowerScheduler.Application.Features.Calculations;
using PowerScheduler.Application.Features.Factors;
using PowerScheduler.Application.Features.Factors.BuiltIn;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Interfaces;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.PluginContract;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class PluginsSliceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "powerscheduler-tests-" + Guid.NewGuid().ToString("N"));

    public PluginsSliceTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Loaded assemblies stay locked until the process exits.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }

    private static Dictionary<string, string> Names(string name) => new()
    {
        [PluginLanguages.Ukrainian] = name,
        [PluginLanguages.English] = name
    };

    private sealed class StubFactor : IScheduleFactor
    {
        public StubFactor(string key)
        {
            Key = key;
        }

        public string Key { get; }

        public IReadOnlyDictionary<string, string> DisplayNames => Names(Key);

        public double DefaultWeight => 0.5;

        public Task<FactorResult> EvaluateAsync(FactorContext context, CancellationToken cancellationToken) =>
            Task.FromResult(new FactorResult { FactorKey = Key, Scores = [] });
    }

    /// <summary>The built-in plugins are made when the registry is, so their dependencies have to exist.</summary>
    private sealed class NoWeather : PowerScheduler.Application.Features.Factors.Interfaces.IWeatherProvider
    {
        public Task<IReadOnlyList<PowerScheduler.Application.Features.Factors.Interfaces.WeatherForecast>> GetForecastAsync(
            string regionCode,
            Interval period,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PowerScheduler.Application.Features.Factors.Interfaces.WeatherForecast>>([]);
    }

    private sealed class StubSolver : IScheduleSolver
    {
        public StubSolver(string key)
        {
            Key = key;
        }

        public string Key { get; }

        public IReadOnlyDictionary<string, string> DisplayNames => Names(Key);

        public Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken) =>
            Task.FromResult(new SchedulingSolution { Assignments = [] });
    }

    private static LoadedPlugin Candidate(
        string file,
        IReadOnlyList<IScheduleFactor>? factors = null,
        IReadOnlyList<IScheduleSolver>? solvers = null) => new()
    {
        FileName = file,
        Name = LocalizedName.Create(Path.GetFileNameWithoutExtension(file), Path.GetFileNameWithoutExtension(file)),
        Version = "1.0.0.0",
        Factors = factors ?? [],
        Solvers = solvers ?? []
    };

    private string CopyHostAssemblyAsPlugin(string fileName)
    {
        var path = Path.Combine(_folder, fileName);
        File.Copy(typeof(NightHoursFactor).Assembly.Location, path);
        return path;
    }

    [Fact]
    public void Loader_ReturnsNothingForMissingFolder()
    {
        PluginLoader.LoadFolder(Path.Combine(_folder, "does-not-exist")).ShouldBeEmpty();
    }

    [Fact]
    public void Loader_ReportsBrokenDllWithoutThrowing()
    {
        File.WriteAllText(Path.Combine(_folder, "broken.dll"), "this is not an assembly");

        var plugin = PluginLoader.LoadFolder(_folder).Single();

        plugin.FileName.ShouldBe("broken.dll");
        plugin.Name.En.ShouldBe("broken");
        plugin.Error.ShouldNotBeNullOrWhiteSpace();
        plugin.Factors.ShouldBeEmpty();
        plugin.Solvers.ShouldBeEmpty();
    }

    [Fact]
    public void Loader_InstantiatesFactorsAndSolversFromIsolatedContext()
    {
        CopyHostAssemblyAsPlugin("sample.dll");

        var plugin = PluginLoader.LoadFolder(_folder).Single();

        plugin.Error.ShouldBeNull();
        plugin.Name.En.ShouldBe("PowerScheduler (built-in)");
        plugin.Name.Uk.ShouldBe("PowerScheduler (вбудовані)");
        plugin.Factors.Select(f => f.Key).ShouldContain(NightHoursFactor.FactorKey);
        plugin.Solvers.Select(s => s.Key).ShouldContain("weighted-greedy");
        plugin.Warnings.ShouldContain(w => w.Contains("parameterless constructor"));

        var factor = plugin.Factors.Single(f => f.Key == NightHoursFactor.FactorKey);
        factor.GetType().ShouldNotBe(typeof(NightHoursFactor));
        System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(factor.GetType().Assembly)
            .ShouldBeOfType<PluginLoadContext>();
        factor.ShouldBeAssignableTo<IScheduleFactor>();
    }

    [Fact]
    public async Task Loader_PluginFactorsAreUsableThroughTheSharedContract()
    {
        CopyHostAssemblyAsPlugin("sample.dll");
        var factor = PluginLoader.LoadFolder(_folder).Single().Factors.Single(f => f.Key == NightHoursFactor.FactorKey);

        var start = Instant.FromUtc(2026, 1, 1, 0, 0);
        var result = await factor.EvaluateAsync(
            new FactorContext
            {
                RegionId = Guid.NewGuid(),
                RegionCode = "kyiv",
                TimeZone = DateTimeZone.Utc,
                Period = new Interval(start, start + Duration.FromHours(2)),
                Slots = [new SlotDescriptor { Index = 0, Interval = new Interval(start, start + Duration.FromHours(1)) }]
            },
            CancellationToken.None);

        result.Scores.Single().Tolerance.ShouldBe(1.0);
    }

    [Fact]
    public void AddPlugins_RegistersAcceptedKeysAndExposesRegistry()
    {
        var services = new ServiceCollection();
        services.AddPlugins(
        [
            Candidate(
                "acme.dll",
                [new StubFactor("acme-factor")],
                [new StubSolver("acme-solver")])
        ]);

        using var provider = services.BuildServiceProvider();

        var registry = provider.GetRequiredService<IPluginRegistry>();
        registry.Factors.Select(f => f.Key).ShouldBe(["acme-factor"]);
        registry.Solvers.Select(s => s.Key).ShouldBe(["acme-solver"]);
        registry.IsFactorKeyTaken("acme-factor").ShouldBeTrue();

        var registered = registry.Plugins.Single();
        registered.Factors.Count.ShouldBe(1);
        registered.Solvers.Count.ShouldBe(1);
        registered.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public void AddPlugins_RejectsKeysClashingWithBuiltIns()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<PowerScheduler.Application.Features.Factors.Interfaces.IWeatherProvider, NoWeather>();
        services.AddBuiltInFactors();
        services.AddBuiltInSolvers();
        services.AddPlugins(
        [
            Candidate(
                "evil.dll",
                [new StubFactor(WeatherFactor.FactorKey), new StubFactor("fresh-factor")],
                [new StubSolver("weighted-greedy")])
        ]);

        using var provider = services.BuildServiceProvider();

        var registered = provider.GetRequiredService<IPluginRegistry>().Plugins.Single(plugin => !plugin.IsBuiltIn);
        registered.Factors.Select(f => f.Key).ShouldBe(["fresh-factor"]);
        registered.Solvers.ShouldBeEmpty();
        registered.Warnings.Count.ShouldBe(2);
        registered.Warnings.ShouldAllBe(w => w.Contains("already registered"));
        provider.GetRequiredKeyedService<IScheduleSolver>("weighted-greedy").ShouldBeOfType<
            PowerScheduler.Application.Features.Calculations.Solvers.WeightedGreedySolver>();
    }

    [Fact]
    public void AddPlugins_RejectsDuplicateKeysAcrossPlugins()
    {
        var services = new ServiceCollection();
        services.AddPlugins(
        [
            Candidate("first.dll", [new StubFactor("shared-key")]),
            Candidate("second.dll", [new StubFactor("shared-key")])
        ]);

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IPluginRegistry>();
        var plugins = registry.Plugins;

        plugins[0].Factors.Count.ShouldBe(1);
        plugins[1].Factors.ShouldBeEmpty();
        plugins[1].Warnings.ShouldHaveSingleItem();
        registry.Factors.Count.ShouldBe(1);
    }

    [Fact]
    public void Registry_AcceptsAPluginWhileRunning_AndRejectsItsClashingKeys()
    {
        var services = new ServiceCollection();
        services.AddPlugins([Candidate("first.dll", [new StubFactor("taken")])]);
        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IPluginRegistry>();

        var added = registry.Register(Candidate("later.dll", [new StubFactor("fresh"), new StubFactor("taken")], [new StubSolver("fresh-solver")]));

        added.Factors.Select(f => f.Key).ShouldBe(["fresh"]);
        added.Warnings.ShouldHaveSingleItem();
        registry.Plugins.Count.ShouldBe(2);
        registry.Factors.Select(f => f.Key).ShouldBe(["taken", "fresh"]);
        registry.Solvers.Select(x => x.Key).ShouldBe(["fresh-solver"]);
        registry.IsSolverKeyTaken("fresh-solver").ShouldBeTrue();
        registry.IsSolverKeyTaken("other").ShouldBeFalse();
    }

    [Fact]
    public void Registry_UnregisterRemovesComponentsAndReleasesKeys()
    {
        var registry = new PluginRegistry([], []);
        registry.Register(Candidate("first.dll", [new StubFactor("first-factor")], [new StubSolver("first-solver")]));
        registry.Register(Candidate("second.dll", [new StubFactor("second-factor")]));

        registry.Unregister("FIRST.DLL").ShouldBeTrue();

        registry.Plugins.Select(plugin => plugin.FileName).ShouldBe(["second.dll"]);
        registry.Factors.Select(factor => factor.Key).ShouldBe(["second-factor"]);
        registry.Solvers.ShouldBeEmpty();
        registry.IsFactorKeyTaken("first-factor").ShouldBeFalse();
        registry.IsSolverKeyTaken("first-solver").ShouldBeFalse();
        registry.Register(Candidate("replacement.dll", [new StubFactor("first-factor")])).Factors
            .Select(factor => factor.Key).ShouldBe(["first-factor"]);
    }

    [Theory]
    [InlineData("Not Kebab")]
    [InlineData("under_score")]
    [InlineData("")]
    public void AddPlugins_RejectsInvalidKeys(string key)
    {
        var services = new ServiceCollection();
        services.AddPlugins([Candidate("bad.dll", [new StubFactor(key)], [new StubSolver(key)])]);

        using var provider = services.BuildServiceProvider();
        var plugin = provider.GetRequiredService<IPluginRegistry>().Plugins.Single();

        plugin.Factors.ShouldBeEmpty();
        plugin.Solvers.ShouldBeEmpty();
        plugin.Warnings.Count.ShouldBe(2);
        provider.GetServices<IScheduleFactor>().ShouldBeEmpty();
    }

    [Fact]
    public void AddPlugins_KeepsFailedPluginsInRegistryWithoutRegisteringAnything()
    {
        var services = new ServiceCollection();
        services.AddPlugins(
        [
            new LoadedPlugin { FileName = "bad.dll", Name = LocalizedName.Create("bad", "bad"), Version = "unknown", Error = "BadImageFormat" }
        ]);

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IPluginRegistry>().Plugins.Single().Error.ShouldBe("BadImageFormat");
        provider.GetServices<IScheduleFactor>().ShouldBeEmpty();
    }

    [Fact]
    public void AddPlugins_WithEmptyFolder_RegistersEmptyRegistry()
    {
        var services = new ServiceCollection();
        services.AddPlugins(_folder);

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IPluginRegistry>().Plugins.ShouldBeEmpty();
    }

    [Fact]
    public void BuiltInSolvers_AreRegisteredByKey()
    {
        var services = new ServiceCollection();
        services.AddBuiltInSolvers();

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredKeyedService<IScheduleSolver>("round-robin-fairness").ShouldNotBeNull();
        provider.GetRequiredKeyedService<IScheduleSolver>("weighted-greedy").ShouldNotBeNull();
        provider.GetServices<IScheduleSolver>().Count().ShouldBe(2);
    }

    [Fact]
    public void AddScheduleSolver_RejectsInvalidKey()
    {
        Should.Throw<ArgumentException>(() => new ServiceCollection().AddScheduleSolver<StubSolverWithDefaultCtor>("Bad Key"));
    }

    private sealed class StubSolverWithDefaultCtor : IScheduleSolver
    {
        public string Key => "x";

        public IReadOnlyDictionary<string, string> DisplayNames => Names("x");

        public Task<SchedulingSolution> SolveAsync(SchedulingProblem problem, CancellationToken cancellationToken) =>
            Task.FromResult(new SchedulingSolution { Assignments = [] });
    }

    [Fact]
    public void Plugin_AdaptsToResponse()
    {
        var plugin = PowerScheduler.Domain.Entities.Plugin.Create("acme.dll", LocalizedName.Create("Акме", "Acme"), "1.0.0.0", ["f"], ["s"]);

        var response = plugin.Adapt<PluginResponse>();

        response.Id.ShouldBe(plugin.Id);
        response.FileName.ShouldBe("acme.dll");
        response.Enabled.ShouldBeTrue();
        response.Loaded.ShouldBeTrue();
        response.FactorKeys.ShouldBe(["f"]);
        response.SolverKeys.ShouldBe(["s"]);
    }

    [Fact]
    public void Inspect_ReadsKeysWithoutLockingTheFile()
    {
        var path = CopyHostAssemblyAsPlugin("inspect.dll");

        var plugin = PluginLoader.Inspect(path);

        plugin.Error.ShouldBeNull();
        plugin.Factors.Select(f => f.Key).ShouldContain(NightHoursFactor.FactorKey);
        plugin.Solvers.Select(s => s.Key).ShouldContain("weighted-greedy");

        File.Move(path, Path.Combine(_folder, "moved.dll"));
        File.Exists(Path.Combine(_folder, "moved.dll")).ShouldBeTrue();
    }

    [Fact]
    public void Inspect_ReportsAnErrorForAFileThatIsNotAnAssembly()
    {
        var path = Path.Combine(_folder, "broken.tmp");
        File.WriteAllText(path, "this is not an assembly");

        var plugin = PluginLoader.Inspect(path);

        plugin.Error.ShouldNotBeNull();
        plugin.Factors.ShouldBeEmpty();
        plugin.Solvers.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("acme.dll", "acme.dll")]
    [InlineData("  Acme.Plugin.DLL ", "Acme.Plugin.DLL")]
    public void FileRules_AcceptPlainDllNames(string input, string expected)
    {
        PluginFileRules.TryNormalizeFileName(input, out var normalized, out _).ShouldBeTrue();
        normalized.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".dll")]
    [InlineData("acme.exe")]
    [InlineData("acme")]
    [InlineData("..\evil.dll")]
    [InlineData("../evil.dll")]
    [InlineData("sub/evil.dll")]
    public void FileRules_RejectNamesThatAreNotPlainDllNames(string? input)
    {
        PluginFileRules.TryNormalizeFileName(input, out var normalized, out var error).ShouldBeFalse();
        normalized.ShouldBeEmpty();
        error.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task CopyLimited_CopiesAStreamThatFitsTheLimit()
    {
        var destination = Path.Combine(_folder, "copy.tmp");
        await using var source = new MemoryStream([1, 2, 3, 4]);

        var copied = await PluginFileRules.TryCopyLimitedAsync(source, destination, 4, CancellationToken.None);

        copied.ShouldBeTrue();
        (await File.ReadAllBytesAsync(destination)).ShouldBe([1, 2, 3, 4]);
    }

    [Fact]
    public async Task CopyLimited_RejectsAStreamOverTheLimit()
    {
        var destination = Path.Combine(_folder, "big.tmp");
        await using var source = new MemoryStream([1, 2, 3, 4, 5]);

        var copied = await PluginFileRules.TryCopyLimitedAsync(source, destination, 4, CancellationToken.None);

        copied.ShouldBeFalse();
    }

    [Fact]
    public async Task CopyLimited_RejectsAnEmptyStream()
    {
        var destination = Path.Combine(_folder, "empty.tmp");
        await using var source = new MemoryStream([]);

        var copied = await PluginFileRules.TryCopyLimitedAsync(source, destination, 4, CancellationToken.None);

        copied.ShouldBeFalse();
    }
}
