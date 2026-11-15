using NodaTime;

namespace PowerScheduler.Application.Features.Settings.Dtos;

public sealed class UpdateSettingsRequest
{
    public required LocalTime DailyGenerationTime { get; init; }

    public required int HorizonDays { get; init; }

    public required int SlotLengthMinutes { get; init; }

    public required bool AutoGenerationEnabled { get; init; }

    public required bool AllowCriticalCuts { get; init; }

    public string? AiBaseUrl { get; init; }

    /// <summary>
    /// A new API key; null keeps the stored one, an empty string clears it.
    /// </summary>
    public string? AiApiKey { get; init; }
}
