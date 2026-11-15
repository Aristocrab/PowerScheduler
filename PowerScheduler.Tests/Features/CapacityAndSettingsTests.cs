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
    public void SettingsValidator_LimitsTheLengthOfUrlAndKey()
    {
        var validator = new UpdateSettingsRequestValidator();
        var ok = new UpdateSettingsRequest
        {
            DailyGenerationTime = new LocalTime(0, 5),
            HorizonDays = 2,
            SlotLengthMinutes = 60,
            AutoGenerationEnabled = true,
            AllowCriticalCuts = true,
            AiBaseUrl = "https://api.example.com",
            AiApiKey = "sk-test"
        };
        var longKey = new UpdateSettingsRequest
        {
            DailyGenerationTime = new LocalTime(0, 5),
            HorizonDays = 2,
            SlotLengthMinutes = 60,
            AutoGenerationEnabled = true,
            AllowCriticalCuts = true,
            AiApiKey = new string('k', UpdateSettingsRequestValidator.ApiKeyMaxLength + 1)
        };
        var longUrl = new UpdateSettingsRequest
        {
            DailyGenerationTime = new LocalTime(0, 5),
            HorizonDays = 2,
            SlotLengthMinutes = 60,
            AutoGenerationEnabled = true,
            AllowCriticalCuts = true,
            AiBaseUrl = "https://" + new string('a', 600)
        };

        validator.Validate(ok).IsValid.ShouldBeTrue();
        validator.Validate(longKey).IsValid.ShouldBeFalse();
        validator.Validate(longUrl).IsValid.ShouldBeFalse();
    }

    private static UpdateSettingsRequest Generation(int horizon, int slot) => new()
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
    public void SettingsValidator_BoundsHorizonAndSlotLength(int horizon, int slot, bool valid)
    {
        new UpdateSettingsRequestValidator().Validate(Generation(horizon, slot)).IsValid.ShouldBe(valid);
    }
}
