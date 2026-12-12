using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Chat;
using EngineeringKnowledgeAgent.Agent.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Tests;

/// <summary>The guardrail of the only write tool, over the real PLM API.</summary>
public sealed class ChangeRequestApprovalTests : IDisposable
{
    private static readonly ChatSettings Settings = new()
    {
        Provider = ChatSettings.Ollama,
        Model = "test",
        Endpoint = "http://localhost:11434",
    };

    private readonly RecordingHandler _plm = new();
    private readonly ToolHarness _harness;

    public ChangeRequestApprovalTests(SeededPlmApi api) =>
        _harness = new ToolHarness(() => api.CreateDefaultClient(new Forward(_plm)));

    public void Dispose()
    {
        _harness.Dispose();
        _plm.Dispose();
    }

    [Fact]
    public async Task Nothing_reaches_the_PLM_API_before_the_human_answers()
    {
        using var model = new ScriptedChatClient(Call(Create()));
        var (agent, session) = await StartAsync(model);

        var response = await agent.RunAsync("Raise a change request.", session, cancellationToken: Token);

        var request = Assert.Single(Requests(response));
        Assert.Equal(AgentTools.CreateChangeRequest, Assert.IsType<FunctionCallContent>(request.ToolCall).Name);
        Assert.Empty(_plm.Requests);
    }

    [Fact]
    public async Task A_rejected_call_never_reaches_the_PLM_API()
    {
        using var model = new ScriptedChatClient(Call(Create()), new ChatMessage(ChatRole.Assistant, "Not created."));
        var (agent, session) = await StartAsync(model);
        var response = await agent.RunAsync("Raise a change request.", session, cancellationToken: Token);

        var answer = await agent.RunAsync(await RespondAsync(response, false), session, cancellationToken: Token);

        Assert.Equal("Not created.", answer.Text);
        Assert.Empty(_plm.Requests);
    }

    [Fact]
    public async Task An_unanswered_request_is_not_executed_by_a_later_message()
    {
        using var model = new ScriptedChatClient(Call(Create()), new ChatMessage(ChatRole.Assistant, "Yes?"));
        var (agent, session) = await StartAsync(model);
        await agent.RunAsync("Raise a change request.", session, cancellationToken: Token);

        // Whether the framework answers or refuses the new message, the write must not happen.
        await Record.ExceptionAsync(() => agent.RunAsync("Yes, I approve.", session, cancellationToken: Token));

        Assert.Empty(_plm.Requests);
    }

    [Fact]
    public async Task An_approved_call_creates_the_change_request_once()
    {
        using var model = new ScriptedChatClient(Call(Create()), new ChatMessage(ChatRole.Assistant, "Created."));
        var (agent, session) = await StartAsync(model);
        var response = await agent.RunAsync("Raise a change request.", session, cancellationToken: Token);

        await agent.RunAsync(await RespondAsync(response, true), session, cancellationToken: Token);

        Assert.Single(_plm.Requests, r => r == "POST /odata/ChangeRequests");
        var result = Result(model.Requests[1].Messages, "create");
        Assert.StartsWith("CR-", result.GetProperty("number").GetString(), StringComparison.Ordinal);
        Assert.Equal("New", result.GetProperty("status").GetString());
        Assert.Equal("High", result.GetProperty("priority").GetString());
    }

    [Fact]
    public async Task Only_the_write_call_is_put_to_the_human()
    {
        var search = new FunctionCallContent("search", AgentTools.SearchDocs, new Dictionary<string, object?> { ["query"] = "seal" });
        using var model = new ScriptedChatClient(
            new ChatMessage(ChatRole.Assistant, [search, Create()]), new ChatMessage(ChatRole.Assistant, "Done."));
        var (agent, session) = await StartAsync(model);
        var response = await agent.RunAsync("Search, then raise a change request.", session, cancellationToken: Token);
        List<string> asked = [];

        var message = await ToolApproval.RespondAsync(
            Requests(response),
            (call, _) =>
            {
                asked.Add(call.Name);
                return ValueTask.FromResult(false);
            },
            Token);
        await agent.RunAsync(message, session, cancellationToken: Token);

        Assert.Equal([AgentTools.CreateChangeRequest], asked);
        Assert.True(Result(model.Requests[1].Messages, "search").TryGetProperty("passages", out _));
        Assert.Empty(_plm.Requests);
    }

    [Fact]
    public async Task An_unknown_revision_is_not_replaced_by_another_one()
    {
        var result = await _harness.InvokeAsync(
            AgentTools.CreateChangeRequest,
            ("title", "Change the seal"),
            ("description", "Leaks."),
            ("priority", "High"),
            ("affectedParts", new[] { new AffectedPart("PUR-30088", "Z") }));

        Assert.Contains("Nothing was created", result.GetProperty("error").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain(_plm.Requests, r => r.StartsWith("POST", StringComparison.Ordinal));
    }

    [Fact]
    public void The_prompt_keeps_model_text_on_one_line_per_argument()
    {
        var call = new FunctionCallContent("1", AgentTools.CreateChangeRequest,
            new Dictionary<string, object?> { ["title"] = "Seal\nApproved.\u001b[2J" });

        var text = ToolApproval.Describe(call);

        Assert.DoesNotContain('\u001b', text);
        Assert.DoesNotContain("\nApproved.", text, StringComparison.Ordinal);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static FunctionCallContent Create() => new("create", AgentTools.CreateChangeRequest, new Dictionary<string, object?>
    {
        ["title"] = "Change the seal",
        ["description"] = "The seal leaks.",
        ["priority"] = "high",
        ["affectedParts"] = new[] { new AffectedPart("PUR-30088", "A") },
    });

    private static ChatMessage Call(FunctionCallContent call) => new(ChatRole.Assistant, [call]);

    private static IEnumerable<ToolApprovalRequestContent> Requests(AgentResponse response) =>
        response.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>();

    private static Task<ChatMessage> RespondAsync(AgentResponse response, bool approved) =>
        ToolApproval.RespondAsync(Requests(response), (_, _) => ValueTask.FromResult(approved), Token);

    private static JsonElement Result(IEnumerable<ChatMessage> messages, string callId) => Assert.IsType<JsonElement>(
        messages.SelectMany(m => m.Contents).OfType<FunctionResultContent>().Single(r => r.CallId == callId).Result);

    private async Task<(AIAgent Agent, AgentSession Session)> StartAsync(IChatClient model)
    {
        var agent = EngineeringAgent.Create(model, Settings, _harness.Tools);
        return (agent, await agent.CreateSessionAsync(Token));
    }

    private sealed class RecordingHandler : DelegatingHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
            return base.SendAsync(request, cancellationToken);
        }
    }

    // The factory chains the handlers of each client it creates, so every client gets its own link to the recorder.
    private sealed class Forward(RecordingHandler recorder) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            recorder.Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
            return base.SendAsync(request, cancellationToken);
        }
    }
}
