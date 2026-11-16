using PowerScheduler.Application.Features.Plugins.Dtos;

namespace PowerScheduler.Application.Features.Plugins.Services;

public interface IPluginWidgetsService
{
    /// <summary>The dashboard widgets of every switched-on plugin.</summary>
    Task<IReadOnlyList<WidgetDescriptorResponse>> GetListAsync(CancellationToken cancellationToken);

    /// <summary>
    /// What one widget shows right now, in the given language ("uk" or "en"). A widget that fails or takes too long
    /// comes back with status "error". Null when there is no such widget or its plugin is switched off.
    /// </summary>
    Task<WidgetDataResponse?> GetDataAsync(string key, string language, CancellationToken cancellationToken);
}
