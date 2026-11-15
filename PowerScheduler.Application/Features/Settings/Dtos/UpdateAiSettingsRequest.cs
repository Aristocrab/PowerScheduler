namespace PowerScheduler.Application.Features.Settings.Dtos;

/// <summary>
/// The connection to the OpenAI-compatible service; only admins may change it, and never through the chat.
/// </summary>
public sealed class UpdateAiSettingsRequest
{
    public string? AiBaseUrl { get; init; }

    public string? AiModel { get; init; }

    /// <summary>
    /// A new API key; null keeps the stored one, an empty string clears it.
    /// </summary>
    public string? AiApiKey { get; init; }
}
