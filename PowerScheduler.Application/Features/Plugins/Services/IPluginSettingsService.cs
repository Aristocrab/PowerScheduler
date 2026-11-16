using PowerScheduler.Application.Features.Plugins.Dtos;
using PowerScheduler.Application.Features.Plugins.Loading;
using PowerScheduler.PluginContract;

namespace PowerScheduler.Application.Features.Plugins.Services;

public interface IPluginSettingsService
{
    /// <summary>The settings sections of every switched-on plugin that declares settings.</summary>
    Task<IReadOnlyList<PluginSettingsSectionResponse>> GetSectionsAsync(CancellationToken cancellationToken);

    /// <summary>Checks and stores the values. A problem is reported as a <c>DomainException</c> naming the fields.</summary>
    Task<PluginSettingsSectionResponse> UpdateAsync(
        Guid pluginId,
        UpdatePluginSettingsRequest request,
        CancellationToken cancellationToken);

    /// <summary>The values a plugin works with: its declared defaults overlaid with what an administrator set.</summary>
    Task<PluginSettings> GetValuesAsync(LoadedPlugin plugin, CancellationToken cancellationToken);

    /// <summary>The settings of a built-in plugin, by its key.</summary>
    Task<PluginSettings> GetValuesForBuiltInAsync(string pluginKey, CancellationToken cancellationToken);

    /// <summary>The settings of the plugin the factor belongs to (empty when it declares none).</summary>
    Task<PluginSettings> GetValuesForFactorAsync(string factorKey, CancellationToken cancellationToken);

    /// <summary>The settings of the plugin the solver belongs to (empty when it declares none).</summary>
    Task<PluginSettings> GetValuesForSolverAsync(string solverKey, CancellationToken cancellationToken);
}
