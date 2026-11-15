namespace PowerScheduler.Application.Common;

/// <summary>
/// A name in both supported languages; the UI picks the one matching the current locale.
/// </summary>
public sealed class LocalizedNameResponse
{
    public required string Uk { get; init; }

    public required string En { get; init; }
}
