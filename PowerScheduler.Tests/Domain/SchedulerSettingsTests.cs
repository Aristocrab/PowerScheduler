using NodaTime;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class SchedulerSettingsTests
{
    [Fact]
    public void CreateDefault_GeneratesShortlyAfterMidnightWithTheFairnessSolverAndNoAiConnection()
    {
        var settings = SchedulerSettings.CreateDefault();

        settings.DailyGenerationTime.ShouldBe(new LocalTime(0, 5));
        settings.ActiveSolverKey.ShouldBe("round-robin-fairness");
        settings.AiBaseUrl.ShouldBeNull();
        settings.AiApiKeyConfigured.ShouldBeFalse();
    }

    [Fact]
    public void ChangeDailyGenerationTime_KeepsOnlyHoursAndMinutes()
    {
        var settings = SchedulerSettings.CreateDefault();

        settings.ChangeDailyGenerationTime(new LocalTime(18, 30, 45));

        settings.DailyGenerationTime.ShouldBe(new LocalTime(18, 30));
    }

    [Fact]
    public void SelectSolver_TrimsAndRequiresAKey()
    {
        var settings = SchedulerSettings.CreateDefault();

        settings.SelectSolver("  weighted-greedy ");

        settings.ActiveSolverKey.ShouldBe("weighted-greedy");
        Should.Throw<DomainException>(() => settings.SelectSolver(" "));
        Should.Throw<DomainException>(() => settings.SelectSolver(new string('a', SchedulerSettings.SolverKeyMaxLength + 1)));
    }

    [Theory]
    [InlineData("https://api.example.com/v1", "https://api.example.com/v1")]
    [InlineData("  http://localhost:11434/v1  ", "http://localhost:11434/v1")]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ChangeAiConnection_AcceptsHttpUrlsAndClearsEmptyOnes(string? input, string? expected)
    {
        var settings = SchedulerSettings.CreateDefault();
        settings.ChangeAiConnection("https://old.example.com");

        settings.ChangeAiConnection(input);

        settings.AiBaseUrl.ShouldBe(expected);
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("ftp://example.com")]
    [InlineData("/relative/path")]
    public void ChangeAiConnection_RejectsOtherValues(string input)
    {
        Should.Throw<DomainException>(() => SchedulerSettings.CreateDefault().ChangeAiConnection(input));
    }

    [Fact]
    public void ChangeAiApiKey_StoresAndClearsTheProtectedKey()
    {
        var settings = SchedulerSettings.CreateDefault();

        settings.ChangeAiApiKey("protected-blob");
        settings.AiApiKeyConfigured.ShouldBeTrue();
        settings.AiApiKeyProtected.ShouldBe("protected-blob");

        settings.ChangeAiApiKey(null);
        settings.AiApiKeyConfigured.ShouldBeFalse();
    }
}
