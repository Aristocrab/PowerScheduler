using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Generation.Services;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Application.Features.Settings.Interfaces;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Settings.Services;

public sealed class SettingsService : ISettingsService
{
    private readonly AppDbContext _db;
    private readonly ISecretProtector _secrets;
    private readonly IScheduleGenerationService _generation;

    public SettingsService(AppDbContext db, ISecretProtector secrets, IScheduleGenerationService generation)
    {
        _db = db;
        _secrets = secrets;
        _generation = generation;
    }

    public async Task<SettingsResponse> GetAsync(CancellationToken cancellationToken) =>
        ToResponse(await _db.GetSettingsAsync(cancellationToken));

    public async Task<SettingsResponse> UpdateGenerationAsync(
        UpdateGenerationSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var settings = await _db.GetSettingsAsync(cancellationToken);
        var before = GenerationSnapshot(settings);

        settings.ChangeDailyGenerationTime(request.DailyGenerationTime);
        settings.ChangeGeneration(
            request.HorizonDays,
            request.SlotLengthMinutes,
            request.AutoGenerationEnabled,
            request.AllowCriticalCuts);

        await _db.SaveChangesAsync(cancellationToken);
        await RebuildIfChangedAsync(before, settings, cancellationToken);
        return ToResponse(settings);
    }

    public async Task<SettingsResponse> UpdateAiAsync(UpdateAiSettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await _db.GetSettingsAsync(cancellationToken);

        settings.ChangeAiConnection(request.AiBaseUrl);
        settings.ChangeAiModel(request.AiModel);

        if (request.AiApiKey is not null)
        {
            settings.ChangeAiApiKey(request.AiApiKey.Length == 0 ? null : _secrets.Protect(request.AiApiKey));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(settings);
    }

    public async Task<SettingsResponse> ResetGenerationDefaultsAsync(CancellationToken cancellationToken)
    {
        var settings = await _db.GetSettingsAsync(cancellationToken);
        var before = GenerationSnapshot(settings);
        settings.ResetGenerationDefaults();
        await _db.SaveChangesAsync(cancellationToken);
        await RebuildIfChangedAsync(before, settings, cancellationToken);
        return ToResponse(settings);
    }

    public async Task EnsureExistsAsync(CancellationToken cancellationToken)
    {
        await _db.GetSettingsAsync(cancellationToken);
    }

    private static (int Horizon, int Slot, bool Auto, bool Critical) GenerationSnapshot(SchedulerSettings settings) =>
        (settings.HorizonDays, settings.SlotLengthMinutes, settings.AutoGenerationEnabled, settings.AllowCriticalCuts);

    /// <summary>
    /// A changed horizon, slot length or critical-cut rule changes how schedules are built (and switching
    /// automatic generation on should catch up), so rebuild at once. Time and AI changes need no rebuild.
    /// </summary>
    private async Task RebuildIfChangedAsync(
        (int Horizon, int Slot, bool Auto, bool Critical) before,
        SchedulerSettings settings,
        CancellationToken cancellationToken)
    {
        if (GenerationSnapshot(settings) != before)
        {
            await _generation.RequestAutomaticAsync(null, cancellationToken);
        }
    }

    private static SettingsResponse ToResponse(SchedulerSettings settings) => new()
    {
        DailyGenerationTime = settings.DailyGenerationTime,
        HorizonDays = settings.HorizonDays,
        SlotLengthMinutes = settings.SlotLengthMinutes,
        AutoGenerationEnabled = settings.AutoGenerationEnabled,
        AllowCriticalCuts = settings.AllowCriticalCuts,
        AiBaseUrl = settings.AiBaseUrl,
        AiModel = settings.AiModel,
        AiApiKeyConfigured = settings.AiApiKeyConfigured
    };
}
