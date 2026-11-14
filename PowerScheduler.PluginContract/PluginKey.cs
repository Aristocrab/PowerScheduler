using System.Text.RegularExpressions;

namespace PowerScheduler.PluginContract;

public static partial class PluginKey
{
    public const int MaxLength = 100;

    public static bool IsValid(string? key) =>
        !string.IsNullOrEmpty(key) && key.Length <= MaxLength && KebabCase().IsMatch(key);

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KebabCase();
}
