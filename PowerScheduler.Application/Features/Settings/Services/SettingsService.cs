using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Settings.Dtos;
using PowerScheduler.Application.Features.Settings.Interfaces;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Settings.Services;

public sealed class SettingsService : ISettingsService
{
    private readonly AppDbContext _db;
    private readonly ISecretProtector _secrets;

    public SettingsService(AppDbContext db, ISecretProtector secrets)
    {
        _db = db;
        _secrets = secrets;
    }

    public async Task<SettingsResponse> GetAsync(CancellationToken cancellationToken) =>
        ToResponse(await _db.GetSettingsAsync(cancellationToken));

    public async Task<SettingsResponse> UpdateAsync(UpdateSettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await _db.GetSettingsAsync(cancellationToken);

        settings.ChangeDailyGenerationTime(request.DailyGenerationTime);
        settings.ChangeAiConnection(request.AiBaseUrl);

        if (request.AiApiKey is not null)
        {
            settings.ChangeAiApiKey(request.AiApiKey.Length == 0 ? null : _secrets.Protect(request.AiApiKey));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(settings);
    }

    public async Task EnsureExistsAsync(CancellationToken cancellationToken)
    {
        await _db.GetSettingsAsync(cancellationToken);
    }

    private static SettingsResponse ToResponse(SchedulerSettings settings) => new()
    {
        DailyGenerationTime = settings.DailyGenerationTime,
        AiBaseUrl = settings.AiBaseUrl,
        AiApiKeyConfigured = settings.AiApiKeyConfigured
    };
}
