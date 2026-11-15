namespace PowerScheduler.PluginContract;

/// <summary>
/// The languages every name in a plugin must be provided in.
/// </summary>
public static class PluginLanguages
{
    public const string Ukrainian = "uk";
    public const string English = "en";

    public static IReadOnlyList<string> All { get; } = [Ukrainian, English];
}
