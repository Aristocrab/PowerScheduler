using NodaTime;

namespace PowerScheduler.Application.Features.Settings.Dtos;

/// <summary>
/// The settings that control how schedules are generated; moderators and admins may change them.
/// </summary>
public sealed class UpdateGenerationSettingsRequest
{
    public required LocalTime DailyGenerationTime { get; init; }

    public required int HorizonDays { get; init; }

    public required int SlotLengthMinutes { get; init; }

    public required bool AutoGenerationEnabled { get; init; }

    public required bool AllowCriticalCuts { get; init; }
}
