using Anthropic;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OllamaSharp.Models;

namespace EngineeringKnowledgeAgent.Agent.Chat;

/// <summary>The only provider-specific code: builds an <see cref="IChatClient"/> and its default options.</summary>
public static class ChatClientFactory
{
    public static IChatClient Create(ChatSettings settings)
    {
        Validate(settings);

        if (settings.Provider == ChatSettings.Ollama)
        {
            // A local model on a mid-range GPU can need minutes for a long answer.
            var http = new HttpClient { BaseAddress = new Uri(settings.Endpoint), Timeout = TimeSpan.FromMinutes(10) };
            return new OllamaApiClient(http, settings.Model);
        }

        var client = string.IsNullOrEmpty(settings.ApiKey)
            ? new AnthropicClient()
            : new AnthropicClient { ApiKey = settings.ApiKey };
        return client.AsIChatClient(settings.Model, settings.MaxOutputTokens);
    }

    public static ChatOptions CreateOptions(ChatSettings settings)
    {
        Validate(settings);

        var options = new ChatOptions { MaxOutputTokens = settings.MaxOutputTokens };
        if (settings.Provider == ChatSettings.Ollama)
        {
            options.Temperature = settings.Temperature;
            options.AddOllamaOption(OllamaOption.NumCtx, settings.ContextLength);
            options.AddOllamaOption(OllamaOption.Think, settings.Think);
        }

        return options;
    }

    private static void Validate(ChatSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.Provider is not (ChatSettings.Ollama or ChatSettings.Anthropic))
        {
            throw new InvalidOperationException(
                $"Agent:Chat:Provider must be '{ChatSettings.Ollama}' or '{ChatSettings.Anthropic}'.");
        }

        if (string.IsNullOrWhiteSpace(settings.Model))
        {
            throw new InvalidOperationException("Agent:Chat:Model is required.");
        }

        if (settings.Provider == ChatSettings.Ollama && !Uri.IsWellFormedUriString(settings.Endpoint, UriKind.Absolute))
        {
            throw new InvalidOperationException("Agent:Chat:Endpoint must be the URL of Ollama.");
        }
    }
}
