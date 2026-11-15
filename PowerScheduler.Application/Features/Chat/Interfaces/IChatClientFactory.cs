using Microsoft.Extensions.AI;

namespace PowerScheduler.Application.Features.Chat.Interfaces;

/// <summary>
/// Creates the client of an OpenAI-compatible service; a port so the chat can be tested without a network.
/// </summary>
public interface IChatClientFactory
{
    IChatClient Create(string baseUrl, string apiKey, string model);

    /// <summary>
    /// The ids of the models the service offers (<c>GET {baseUrl}/models</c>), sorted.
    /// </summary>
    Task<IReadOnlyList<string>> ListModelsAsync(string baseUrl, string apiKey, CancellationToken cancellationToken);
}
