using NodaTime;
using PowerScheduler.Application.Features.Algorithms.Dtos;
using PowerScheduler.Application.Features.Algorithms.Validators;
using PowerScheduler.Application.Features.Capacity.Dtos;
using PowerScheduler.Application.Features.Capacity.Validators;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Application.Features.Settings.Validators;
using Shouldly;

namespace PowerScheduler.Tests.Features;

public sealed class CapacityAndSettingsTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData(0.0, true)]
    [InlineData(250.5, true)]
    [InlineData(-1.0, false)]
    [InlineData(2_000_000.0, false)]
    public void CapacityValidator_AcceptsNullAndSaneNumbers(double? value, bool valid)
    {
        var request = new UpdateRegionCapacityRequest { CapacityMw = value is null ? null : (decimal)value.Value };

        new UpdateRegionCapacityRequestValidator().Validate(request).IsValid.ShouldBe(valid);
    }

    [Theory]
    [InlineData("round-robin-fairness", true)]
    [InlineData("a", true)]
    [InlineData("Round Robin", false)]
    [InlineData("", false)]
    public void ActiveAlgorithmValidator_RequiresAKebabCaseKey(string key, bool valid)
    {
        new SelectActiveAlgorithmRequestValidator().Validate(new SelectActiveAlgorithmRequest { Key = key })
            .IsValid.ShouldBe(valid);
    }

    [Fact]
    public void AiSettingsValidator_LimitsTheLengthOfUrlModelAndKey()
    {
        var validator = new UpdateAiSettingsRequestValidator();

        validator.Validate(new UpdateAiSettingsRequest
        {
            AiBaseUrl = "https://api.example.com",
            AiModel = "gpt-4o-mini",
            AiApiKey = "sk-test"
        }).IsValid.ShouldBeTrue();
        validator.Validate(new UpdateAiSettingsRequest { AiApiKey = new string('k', UpdateAiSettingsRequestValidator.ApiKeyMaxLength + 1) })
            .IsValid.ShouldBeFalse();
        validator.Validate(new UpdateAiSettingsRequest { AiBaseUrl = "https://" + new string('a', 600) }).IsValid.ShouldBeFalse();
        validator.Validate(new UpdateAiSettingsRequest { AiModel = new string('m', 101) }).IsValid.ShouldBeFalse();
    }

    private static UpdateGenerationSettingsRequest Generation(int horizon, int slot) => new()
    {
        DailyGenerationTime = new LocalTime(0, 5),
        HorizonDays = horizon,
        SlotLengthMinutes = slot,
        AutoGenerationEnabled = true,
        AllowCriticalCuts = true
    };

    [Theory]
    [InlineData(1, 60, true)]
    [InlineData(7, 15, true)]
    [InlineData(2, 30, true)]
    [InlineData(0, 60, false)]
    [InlineData(8, 60, false)]
    [InlineData(2, 45, false)]
    [InlineData(2, 5, false)]
    [InlineData(2, 120, false)]
    public void GenerationValidator_BoundsHorizonAndSlotLength(int horizon, int slot, bool valid)
    {
        new UpdateGenerationSettingsRequestValidator().Validate(Generation(horizon, slot)).IsValid.ShouldBe(valid);
    }
}
