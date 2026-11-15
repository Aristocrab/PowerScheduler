using NodaTime;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

/// <summary>
/// The single row of system-wide settings: when schedules are generated each day, which algorithm builds
/// them, and the connection to an OpenAI-compatible service (stored for later use).
/// </summary>
public sealed class SchedulerSettings : Entity
{
    public const int SolverKeyMaxLength = 100;
    public const int UrlMaxLength = 500;
    public const string DefaultSolverKey = "round-robin-fairness";

    private SchedulerSettings()
    {
    }

    public LocalTime DailyGenerationTime { get; private set; }

    public string ActiveSolverKey { get; private set; } = DefaultSolverKey;

    public string? AiBaseUrl { get; private set; }

    /// <summary>
    /// The API key after protection (encrypted); the plain key is never stored.
    /// </summary>
    public string? AiApiKeyProtected { get; private set; }

    public bool AiApiKeyConfigured => !string.IsNullOrEmpty(AiApiKeyProtected);

    public static SchedulerSettings CreateDefault() => new()
    {
        DailyGenerationTime = new LocalTime(0, 5)
    };

    public void ChangeDailyGenerationTime(LocalTime time)
    {
        DailyGenerationTime = new LocalTime(time.Hour, time.Minute);
    }

    public void SelectSolver(string solverKey)
    {
        if (string.IsNullOrWhiteSpace(solverKey) || solverKey.Length > SolverKeyMaxLength)
        {
            throw new DomainException("Solver key is required.");
        }

        ActiveSolverKey = solverKey.Trim();
    }

    public void ChangeAiConnection(string? baseUrl)
    {
        var trimmed = baseUrl?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            AiBaseUrl = null;
            return;
        }

        if (trimmed.Length > UrlMaxLength || !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException("AI base URL must be an absolute http(s) URL.");
        }

        AiBaseUrl = trimmed;
    }

    public void ChangeAiApiKey(string? protectedKey)
    {
        AiApiKeyProtected = string.IsNullOrEmpty(protectedKey) ? null : protectedKey;
    }
}
