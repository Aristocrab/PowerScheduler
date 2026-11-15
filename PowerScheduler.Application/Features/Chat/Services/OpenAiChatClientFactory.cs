using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;
using PowerScheduler.Application.Features.Chat.Interfaces;

namespace PowerScheduler.Application.Features.Chat.Services;

/// <summary>
/// Registered explicitly in <c>Program.cs</c> (its name does not end in "Service").
/// </summary>
public sealed class OpenAiChatClientFactory : IChatClientFactory
{
    public IChatClient Create(string baseUrl, string apiKey, string model)
    {
        return CreateClient(baseUrl, apiKey).GetChatClient(model).AsIChatClient();
    }

    public async Task<IReadOnlyList<string>> ListModelsAsync(string baseUrl, string apiKey, CancellationToken cancellationToken)
    {
        var models = await CreateClient(baseUrl, apiKey).GetOpenAIModelClient().GetModelsAsync(cancellationToken);
        return [.. models.Value.Select(model => model.Id).Order(StringComparer.OrdinalIgnoreCase)];
    }

    private static OpenAIClient CreateClient(string baseUrl, string apiKey) =>
        new(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = new Uri(baseUrl) });
}
