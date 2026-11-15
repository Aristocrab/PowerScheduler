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
        var client = new OpenAIClient(
            new ApiKeyCredential(apiKey),
            new OpenAIClientOptions { Endpoint = new Uri(baseUrl) });

        return client.GetChatClient(model).AsIChatClient();
    }
}
