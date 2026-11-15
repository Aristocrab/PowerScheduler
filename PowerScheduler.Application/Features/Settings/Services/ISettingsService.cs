using PowerScheduler.Application.Features.Settings.Dtos;

namespace PowerScheduler.Application.Features.Settings.Services;

public interface ISettingsService
{
    Task<SettingsResponse> GetAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Changes the generation settings (time, horizon, slot length, automatic generation, critical cuts).
    /// </summary>
    Task<SettingsResponse> UpdateGenerationAsync(UpdateGenerationSettingsRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the connection to the OpenAI-compatible service (URL, model, API key).
    /// </summary>
    Task<SettingsResponse> UpdateAiAsync(UpdateAiSettingsRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Asks the AI service which models it offers.
    /// </summary>
    Task<AiModelsResponse> ListAiModelsAsync(ListAiModelsRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Puts the horizon, slot length, automatic generation and critical-cut settings back to their defaults.
    /// </summary>
    Task<SettingsResponse> ResetGenerationDefaultsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Makes sure the settings row exists (called at startup).
    /// </summary>
    Task EnsureExistsAsync(CancellationToken cancellationToken);
}
