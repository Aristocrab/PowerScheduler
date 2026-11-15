using NodaTime;

namespace PowerScheduler.Application.Features.Settings.Dtos;

public sealed class SettingsResponse
{
    /// <summary>
    /// When, in Kyiv time, the generator adds the schedules of the next day.
    /// </summary>
    public required LocalTime DailyGenerationTime { get; init; }

    public required int HorizonDays { get; init; }

    public required int SlotLengthMinutes { get; init; }

    public required bool AutoGenerationEnabled { get; init; }

    public required bool AllowCriticalCuts { get; init; }

    public string? AiBaseUrl { get; init; }

    public string? AiModel { get; init; }

    /// <summary>
    /// Whether an API key is stored. The key itself is never returned.
    /// </summary>
    public required bool AiApiKeyConfigured { get; init; }
}
