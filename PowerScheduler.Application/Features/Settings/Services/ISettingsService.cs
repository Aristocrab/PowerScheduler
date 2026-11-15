using PowerScheduler.Application.Features.Settings.Dtos;

namespace PowerScheduler.Application.Features.Settings.Services;

public interface ISettingsService
{
    Task<SettingsResponse> GetAsync(CancellationToken cancellationToken);

    Task<SettingsResponse> UpdateAsync(UpdateSettingsRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Makes sure the settings row exists (called at startup).
    /// </summary>
    Task EnsureExistsAsync(CancellationToken cancellationToken);
}
