using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EngineeringKnowledgeAgent.Agent;
using EngineeringKnowledgeAgent.Agent.Chat;
using EngineeringKnowledgeAgent.Agent.Plm;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Evals.Dataset;
using EngineeringKnowledgeAgent.Evals.Judging;
using EngineeringKnowledgeAgent.Evals.Running;
using EngineeringKnowledgeAgent.Rag.Search;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace EngineeringKnowledgeAgent.Evals.Tests;

/// <summary>The runner with the real agent and tools over a scripted model and a fake PLM API.</summary>
public sealed class EvalRunnerTests
{
    private static readonly ChatSettings Settings = new()
    {
        Provider = ChatSettings.Ollama,
        Model = "test",
        Endpoint = "http://localhost:11434",
    };

    [Theory]
    [InlineData(ApprovalDecision.Approve, true)]
    [InlineData(ApprovalDecision.Reject, false)]
    public async Task Gives_the_decision_of_the_case_and_does_not_write_to_the_plm_system(
        ApprovalDecision decision, bool created)
    {
        var plm = new FakePlm();
        await using var services = Services(plm);
        var tools = new AgentTools(services.GetRequiredService<IServiceScopeFactory>(), new ChangeRequestAuthor("evals"));
        using var model = new ScriptedChatClient(
            new ChatMessage(ChatRole.Assistant, [Write("1")]),
            new ChatMessage(ChatRole.Assistant, "Done."));
        using var judge = new ScriptedChatClient(
            new ChatMessage(ChatRole.Assistant, "```json\n{\"grounded\": true, \"correct\": false, \"reason\": \"r\"}\n```"));
        var runner = new EvalRunner(
            NoSearch, EngineeringAgent.Create(model, Settings, tools), new Judge(judge, new ChatOptions()), tools);

        var result = await runner.RunAsync(Case(decision), TestContext.Current.CancellationToken);

        Assert.Null(result.Error);
        Assert.Equal("Done.", result.Answer);
        Assert.Empty(result.ToolProblems!);
        Assert.Single(result.ToolCalls);
        Assert.False(result.Verdict!.Correct);
        Assert.Equal(0, plm.Writes);
        var graded = judge.Requests[0][1].Text;
        Assert.Equal(created, graded.Contains(DryRunPlmHandler.Number, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Reports_a_failing_case_instead_of_stopping()
    {
        var runner = new EvalRunner((_, _) => throw new HttpRequestException("down"));
        var golden = Case(ApprovalDecision.Reject);
        golden.Sources.Add(new ExpectedSource { Document = "synthetic/a.md", Quote = "text" });

        var result = await runner.RunAsync(golden, TestContext.Current.CancellationToken);

        Assert.Equal("HttpRequestException: down", result.Error);
    }

    private static GoldenCase Case(ApprovalDecision decision) => new()
    {
        Id = "case",
        Category = CaseCategory.Approval,
        Question = "Raise a change request.",
        Answer = "Raised.",
        Approval = decision,
        ToolCalls =
        [
            new ExpectedToolCall
            {
                Tool = AgentTools.CreateChangeRequest,
                Arguments = new() { ["priority"] = "High" },
            },
        ],
    };

    private static FunctionCallContent Write(string id) => new(id, AgentTools.CreateChangeRequest, new Dictionary<string, object?>
    {
        ["title"] = "Change",
        ["description"] = "Why",
        ["priority"] = "High",
        ["affectedParts"] = JsonSerializer.SerializeToElement(new[] { new { number = "PUR-30001", revision = "A" } }),
    });

    private static Task<IReadOnlyList<SearchResult>> NoSearch(string query, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SearchResult>>([]);

    private static ServiceProvider Services(FakePlm plm)
    {
        var services = new ServiceCollection();
        services.AddHttpClient<PlmClient>(client => client.BaseAddress = new Uri("http://plm/"))
            .ConfigurePrimaryHttpMessageHandler(() => plm)
            .AddHttpMessageHandler(() => new DryRunPlmHandler());
        return services.BuildServiceProvider();
    }

    private sealed class FakePlm : HttpMessageHandler
    {
        public int Writes { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method != HttpMethod.Get)
            {
                Writes++;
            }

            var part = new PlmPart(1, "PUR-30001", "A", "Part", null, "Purchased", "Released", "EA", null);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { value = new[] { part } }),
            });
        }
    }

    private sealed class ScriptedChatClient(params ChatMessage[] replies) : IChatClient
    {
        private readonly Queue<ChatMessage> _replies = new(replies);

        public List<List<ChatMessage>> Requests { get; } = [];

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            Requests.Add([.. messages]);
            return Task.FromResult(new ChatResponse(_replies.Dequeue()));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
