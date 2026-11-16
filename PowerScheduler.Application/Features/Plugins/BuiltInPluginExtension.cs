using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins;

/// <summary>
/// The settings and dashboard widgets of a built-in plugin. A built-in plugin has no DLL, so these cannot come from
/// the plugin registry; they are registered with the application and matched to the plugin by its key
/// (<see cref="BuiltInPluginDescriptor.Key"/>).
/// </summary>
public sealed class BuiltInPluginExtension
{
    public BuiltInPluginExtension(string pluginKey, IPluginSettings? settings, IReadOnlyList<IDashboardWidget> widgets)
    {
        PluginKey = pluginKey;
        Settings = settings;
        Widgets = widgets;
    }

    public string PluginKey { get; }

    public IPluginSettings? Settings { get; }

    public IReadOnlyList<IDashboardWidget> Widgets { get; }
}
