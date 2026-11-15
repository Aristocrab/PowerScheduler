using PowerScheduler.Application.Features.PluginAuthoring.Dtos;

namespace PowerScheduler.Application.Features.PluginAuthoring.Services;

public interface IPluginAuthoringService
{
    /// <summary>
    /// Compiles and analyses the code without running it: it is safe to call before anyone has read the code.
    /// </summary>
    Task<AuthorPluginResult> CheckAsync(AuthorPluginRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Compiles the code, runs it once on a small made-up problem and, if all is well, stores it as a plugin that
    /// starts switched off. It runs the code, so call it only after an admin confirmed that code.
    /// </summary>
    Task<AuthorPluginResult> CreateAsync(AuthorPluginRequest request, CancellationToken cancellationToken);
}
