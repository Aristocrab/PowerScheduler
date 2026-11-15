using PowerScheduler.Application.Common;
using PowerScheduler.Application.Features.Plugins.Dtos;

namespace PowerScheduler.Application.Features.Plugins.Services;

public interface IPluginsService
{
    Task<PagedResult<PluginResponse>> GetListAsync(int page, int pageSize, CancellationToken cancellationToken);

    Task<PluginResponse?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<PluginDownloadResponse?> GetDownloadAsync(Guid id, CancellationToken cancellationToken);

    Task<PluginDeleteOutcome> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<PluginResponse?> SetEnabledAsync(Guid id, bool enabled, CancellationToken cancellationToken);

    Task<int> SyncLoadedPluginsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Makes sure every built-in factor and algorithm has its built-in plugin row.
    /// </summary>
    Task EnsureBuiltInPluginsAsync(CancellationToken cancellationToken);
}
