using NodaTime;
using PowerScheduler.Domain.Entities.Shared;

namespace PowerScheduler.Domain.Entities;

/// <summary>
/// The single row of system-wide settings: when and how schedules are generated, which algorithm builds
/// them, and the connection to an OpenAI-compatible service (stored for later use).
/// </summary>
public sealed class SchedulerSettings : Entity
{
    public const int SolverKeyMaxLength = 100;
    public const int UrlMaxLength = 500;
    public const int ModelMaxLength = 100;
    public const string DefaultSolverKey = "round-robin-fairness";

    public const int MinHorizonDays = 1;
    public const int MaxHorizonDays = 7;
    public const int DefaultHorizonDays = 2;

    public static readonly IReadOnlyList<int> AllowedSlotLengthsMinutes = [15, 30, 60];
    public const int DefaultSlotLengthMinutes = 60;

    private SchedulerSettings()
    {
    }

    public LocalTime DailyGenerationTime { get; private set; }

    public string ActiveSolverKey { get; private set; } = DefaultSolverKey;

    /// <summary>
    /// How many calendar days (starting today) always have a schedule.
    /// </summary>
    public int HorizonDays { get; private set; } = DefaultHorizonDays;

    /// <summary>
    /// The length of one planning slot; changes only affect the part of the schedule that has not started.
    /// </summary>
    public int SlotLengthMinutes { get; private set; } = DefaultSlotLengthMinutes;

    /// <summary>
    /// When off, the system does not start generations by itself (daily, at startup, after changes); the
    /// manual "generate" action still works.
    /// </summary>
    public bool AutoGenerationEnabled { get; private set; } = true;

    /// <summary>
    /// Whether critical consumers may be switched off as a last resort when nothing else covers the deficit.
    /// </summary>
    public bool AllowCriticalCuts { get; private set; } = true;

    public string? AiBaseUrl { get; private set; }

    /// <summary>
    /// The API key after protection (encrypted); the plain key is never stored.
    /// </summary>
    public string? AiApiKeyProtected { get; private set; }

    /// <summary>
    /// The name of the chat model (for example <c>gpt-4o-mini</c>) used with the OpenAI-compatible service.
    /// </summary>
    public string? AiModel { get; private set; }

    public bool AiApiKeyConfigured => !string.IsNullOrEmpty(AiApiKeyProtected);

    /// <summary>
    /// Whether the chat can be used: the service URL, the API key and the model are all set.
    /// </summary>
    public bool AiConfigured => !string.IsNullOrEmpty(AiBaseUrl) && AiApiKeyConfigured && !string.IsNullOrEmpty(AiModel);

    public static SchedulerSettings CreateDefault() => new()
    {
        DailyGenerationTime = new LocalTime(0, 5)
    };

    public void ChangeDailyGenerationTime(LocalTime time)
    {
        DailyGenerationTime = new LocalTime(time.Hour, time.Minute);
    }

    public void ChangeGeneration(int horizonDays, int slotLengthMinutes, bool autoGenerationEnabled, bool allowCriticalCuts)
    {
        if (horizonDays < MinHorizonDays || horizonDays > MaxHorizonDays)
        {
            throw new DomainException($"The planning horizon must be between {MinHorizonDays} and {MaxHorizonDays} days.");
        }

        if (!AllowedSlotLengthsMinutes.Contains(slotLengthMinutes))
        {
            throw new DomainException(
                $"The slot length must be one of {string.Join(", ", AllowedSlotLengthsMinutes)} minutes.");
        }

        HorizonDays = horizonDays;
        SlotLengthMinutes = slotLengthMinutes;
        AutoGenerationEnabled = autoGenerationEnabled;
        AllowCriticalCuts = allowCriticalCuts;
    }

    /// <summary>
    /// Puts the four generation settings back to their defaults; time, algorithm and AI connection are kept.
    /// </summary>
    public void ResetGenerationDefaults()
    {
        ChangeGeneration(DefaultHorizonDays, DefaultSlotLengthMinutes, autoGenerationEnabled: true, allowCriticalCuts: true);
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

    public void ChangeAiModel(string? model)
    {
        var trimmed = model?.Trim();
        if (trimmed is { Length: > ModelMaxLength })
        {
            throw new DomainException($"The AI model name must be at most {ModelMaxLength} characters.");
        }

        AiModel = string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    public void ChangeAiApiKey(string? protectedKey)
    {
        AiApiKeyProtected = string.IsNullOrEmpty(protectedKey) ? null : protectedKey;
    }
}
