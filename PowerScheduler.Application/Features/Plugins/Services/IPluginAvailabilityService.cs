namespace PowerScheduler.Application.Features.Plugins.Services;

public interface IPluginAvailabilityService
{
    Task<PluginAvailability> GetAsync(CancellationToken cancellationToken);
}
