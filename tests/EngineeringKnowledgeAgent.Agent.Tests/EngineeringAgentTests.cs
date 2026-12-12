using EngineeringKnowledgeAgent.Agent.Chat;
using EngineeringKnowledgeAgent.Agent.Tools;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Tests;

public sealed class EngineeringAgentTests : IDisposable
{
    private static readonly ChatSettings Ollama = new()
    {
        Provider = ChatSettings.Ollama,
        Model = "test",
        Endpoint = "http://localhost:11434",
        Temperature = 0.2f,
    };

    private readonly HttpClient _unusedPlm = new() { BaseAddress = new Uri("http://localhost:1/") };
    private readonly ToolHarness _harness;

    public EngineeringAgentTests() => _harness = new ToolHarness(() => _unusedPlm);

    public void Dispose()
    {
        _harness.Dispose();
        _unusedPlm.Dispose();
    }

    [Fact]
    public async Task Runs_the_requested_tool_and_keeps_the_conversation()
    {
        var token = TestContext.Current.CancellationToken;
        using var model = new ScriptedChatClient(
            new ChatMessage(ChatRole.Assistant,
                [new FunctionCallContent("1", AgentTools.SearchDocs, new Dictionary<string, object?> { ["query"] = "safety" })]),
            new ChatMessage(ChatRole.Assistant, "Isolate the pump [DOC-1 rev A, Safety]."),
            new ChatMessage(ChatRole.Assistant, "Yes."));
        var agent = EngineeringAgent.Create(model, Ollama, _harness.Tools);
        var session = await agent.CreateSessionAsync(token);

        var answer = await agent.RunAsync("What comes first?", session, cancellationToken: token);
        await agent.RunAsync("Are you sure?", session, cancellationToken: token);

        Assert.Equal("Isolate the pump [DOC-1 rev A, Safety].", answer.Text);
        var options = model.Requests[0].Options!;
        Assert.Equal(EngineeringAgent.Instructions, options.Instructions);
        Assert.Equal(
            [AgentTools.SearchDocs, AgentTools.GetPart, AgentTools.GetBom, AgentTools.WhereUsed, AgentTools.CreateChangeRequest],
            options.Tools!.Select(t => t.Name));
        Assert.Contains(model.Requests[1].Messages.SelectMany(m => m.Contents), c => c is FunctionResultContent);
        Assert.Contains(model.Requests[2].Messages, m => m.Text == "What comes first?");
        Assert.Contains(model.Requests[2].Messages, m => m.Text == "Are you sure?");
    }

    [Fact]
    public void The_provider_is_chosen_by_configuration()
    {
        using var local = ChatClientFactory.Create(Ollama);
        var claudeSettings = new ChatSettings { Provider = ChatSettings.Anthropic, Model = "claude-test", ApiKey = "test-key" };
        using var claude = ChatClientFactory.Create(claudeSettings);

        Assert.Equal("test", local.GetService<ChatClientMetadata>()!.DefaultModelId);
        Assert.Equal("claude-test", claude.GetService<ChatClientMetadata>()!.DefaultModelId);
        Assert.Equal(0.2f, ChatClientFactory.CreateOptions(Ollama).Temperature);
        Assert.Null(ChatClientFactory.CreateOptions(claudeSettings).Temperature);
    }

    [Theory]
    [InlineData("", "model")]
    [InlineData("OpenAI", "model")]
    [InlineData(ChatSettings.Anthropic, "")]
    public void Incomplete_chat_settings_are_rejected(string provider, string model) =>
        Assert.Throws<InvalidOperationException>(
            () => ChatClientFactory.Create(new ChatSettings { Provider = provider, Model = model }));
}
