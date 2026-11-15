namespace PowerScheduler.PluginContract;

/// <summary>
/// Declares the name of a plugin assembly in both supported languages. Required: an assembly without it
/// is not loaded.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class PluginDisplayNameAttribute : Attribute
{
    public PluginDisplayNameAttribute(string ukrainian, string english)
    {
        Ukrainian = ukrainian;
        English = english;
    }

    public string Ukrainian { get; }

    public string English { get; }
}
