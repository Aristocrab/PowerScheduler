using PowerScheduler.Application.Features.Settings.Dtos;

namespace PowerScheduler.Application.Features.Settings.Services;

public interface ISettingsService
{
    Task<SettingsResponse> GetAsync(CancellationToken cancellationToken);

    Task<SettingsResponse> UpdateAsync(UpdateSettingsRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Puts the horizon, slot length, automatic generation and critical-cut settings back to their defaults.
    /// </summary>
    Task<SettingsResponse> ResetGenerationDefaultsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Makes sure the settings row exists (called at startup).
    /// </summary>
    Task EnsureExistsAsync(CancellationToken cancellationToken);
}
