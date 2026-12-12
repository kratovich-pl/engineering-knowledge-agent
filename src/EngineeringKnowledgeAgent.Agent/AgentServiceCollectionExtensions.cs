using EngineeringKnowledgeAgent.Agent.Chat;
using EngineeringKnowledgeAgent.Agent.Observability;
using EngineeringKnowledgeAgent.Agent.Plm;
using EngineeringKnowledgeAgent.Agent.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EngineeringKnowledgeAgent.Agent;

public static class AgentServiceCollectionExtensions
{
    /// <summary>
    /// Registers the agent, configured by the <c>Agent</c> section. Document search must be registered too (AddRag).
    /// </summary>
    public static IServiceCollection AddEngineeringAgent(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var chat = configuration.GetSection(ChatSettings.SectionName).Get<ChatSettings>() ?? new ChatSettings();
        var plmUrl = configuration["Agent:Plm:BaseUrl"];
        if (!Uri.TryCreate(plmUrl, UriKind.Absolute, out var plmAddress))
        {
            throw new InvalidOperationException("Agent:Plm:BaseUrl must be the URL of the PLM API.");
        }

        var user = configuration["Agent:Plm:RequestedBy"];
        if (string.IsNullOrWhiteSpace(user))
        {
            throw new InvalidOperationException("Agent:Plm:RequestedBy must name the user who raises change requests.");
        }

        services.AddSingleton(new ChangeRequestAuthor(user.Trim()));
        services.AddHttpClient<PlmClient>(client => client.BaseAddress = plmAddress);
        services.AddSingleton(chat);
        services.AddSingleton(_ => ChatClientFactory.Create(chat));
        services.AddSingleton<AgentTools>();
        services.AddSingleton<AIAgent>(provider => EngineeringAgent.Create(
            provider.GetRequiredService<Microsoft.Extensions.AI.IChatClient>(),
            chat,
            provider.GetRequiredService<AgentTools>(),
            configuration.GetSection($"Agent:Pricing:{chat.Model}").Get<ModelPrice>()));
        return services;
    }
}
