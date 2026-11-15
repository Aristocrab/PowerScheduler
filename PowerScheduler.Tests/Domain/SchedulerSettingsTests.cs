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

    [Fact]
    public void CreateDefault_HasTheDefaultGenerationSettings()
    {
        var settings = SchedulerSettings.CreateDefault();

        settings.HorizonDays.ShouldBe(2);
        settings.SlotLengthMinutes.ShouldBe(60);
        settings.AutoGenerationEnabled.ShouldBeTrue();
        settings.AllowCriticalCuts.ShouldBeTrue();
    }

    [Fact]
    public void ChangeGeneration_StoresTheFourValues()
    {
        var settings = SchedulerSettings.CreateDefault();

        settings.ChangeGeneration(5, 30, autoGenerationEnabled: false, allowCriticalCuts: false);

        settings.HorizonDays.ShouldBe(5);
        settings.SlotLengthMinutes.ShouldBe(30);
        settings.AutoGenerationEnabled.ShouldBeFalse();
        settings.AllowCriticalCuts.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(8, 60)]
    [InlineData(-1, 60)]
    [InlineData(2, 0)]
    [InlineData(2, 45)]
    [InlineData(2, 90)]
    public void ChangeGeneration_RejectsValuesOutsideTheAllowedSet(int horizon, int slot)
    {
        var settings = SchedulerSettings.CreateDefault();

        Should.Throw<DomainException>(() => settings.ChangeGeneration(horizon, slot, true, true));

        settings.HorizonDays.ShouldBe(2);
        settings.SlotLengthMinutes.ShouldBe(60);
    }

    [Fact]
    public void ResetGenerationDefaults_RestoresOnlyTheGenerationSettings()
    {
        var settings = SchedulerSettings.CreateDefault();
        settings.ChangeDailyGenerationTime(new LocalTime(3, 30));
        settings.SelectSolver("weighted-greedy");
        settings.ChangeAiConnection("https://api.example.com/v1");
        settings.ChangeGeneration(6, 15, autoGenerationEnabled: false, allowCriticalCuts: false);

        settings.ResetGenerationDefaults();

        settings.HorizonDays.ShouldBe(2);
        settings.SlotLengthMinutes.ShouldBe(60);
        settings.AutoGenerationEnabled.ShouldBeTrue();
        settings.AllowCriticalCuts.ShouldBeTrue();
        settings.DailyGenerationTime.ShouldBe(new LocalTime(3, 30));
        settings.ActiveSolverKey.ShouldBe("weighted-greedy");
        settings.AiBaseUrl.ShouldBe("https://api.example.com/v1");
    }

    [Fact]
    public void AiIsConfiguredOnlyWithUrlKeyAndModel()
    {
        var settings = SchedulerSettings.CreateDefault();
        settings.AiConfigured.ShouldBeFalse();

        settings.ChangeAiConnection("https://api.example.com/v1");
        settings.ChangeAiApiKey("protected-blob");
        settings.AiConfigured.ShouldBeFalse();

        settings.ChangeAiModel("gpt-4o-mini");
        settings.AiConfigured.ShouldBeTrue();

        settings.ChangeAiModel("  ");
        settings.AiModel.ShouldBeNull();
        settings.AiConfigured.ShouldBeFalse();
    }

    [Fact]
    public void ChangeAiModel_TrimsAndRejectsTooLongNames()
    {
        var settings = SchedulerSettings.CreateDefault();

        settings.ChangeAiModel("  gpt-4o-mini ");

        settings.AiModel.ShouldBe("gpt-4o-mini");
        Should.Throw<DomainException>(() => settings.ChangeAiModel(new string('m', SchedulerSettings.ModelMaxLength + 1)));
    }
}
