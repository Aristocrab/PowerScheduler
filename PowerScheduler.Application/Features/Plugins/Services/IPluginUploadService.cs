using PowerScheduler.Application.Features.Plugins.Dtos;

namespace PowerScheduler.Application.Features.Plugins.Services;

public interface IPluginUploadService
{
    Task<UploadPluginResult> UploadAsync(UploadPluginRequest request, CancellationToken cancellationToken);
}
