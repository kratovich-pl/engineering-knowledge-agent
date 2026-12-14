using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text;
using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Plm;
using EngineeringKnowledgeAgent.Agent.Tests;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace EngineeringKnowledgeAgent.Api.Tests;

/// <summary>The HTTP API with a scripted model, a fake document store and a fake PLM system.</summary>
public sealed class ConversationApiTests : IDisposable
{
    private readonly FakePlm _plm = new();
    private readonly List<IDisposable> _disposables = [];

    public void Dispose()
    {
        _disposables.ForEach(d => d.Dispose());
        _plm.Dispose();
    }

    [Fact]
    public async Task Streams_tool_calls_citations_and_text()
    {
        var client = Client(
            Call("1", AgentTools.SearchDocs, ("query", "safety")),
            new ChatMessage(ChatRole.Assistant, "Isolate the pump [DOC-1 rev A, Safety]."));
        var id = await StartAsync(client);

        var events = await SendAsync(client, id, "What comes first?");

        Assert.Equal(["tool_call", "tool_result", "citation", "citation", "text", "done"], Types(events));
        Assert.Equal(AgentTools.SearchDocs, events[0].Data.GetProperty("name").GetString());
        Assert.Equal("safety", events[0].Data.GetProperty("arguments").GetProperty("query").GetString());
        Assert.Equal("ok", events[1].Data.GetProperty("status").GetString());
        Assert.Equal("DOC-1 rev A, Safety", events[2].Data.GetProperty("source").GetString());
        Assert.Equal("Isolate the pump.", events[2].Data.GetProperty("text").GetString());
        Assert.Equal("completed", events[^1].Data.GetProperty("status").GetString());
    }

    [Fact]
    public async Task A_write_waits_for_approval_and_then_runs_once()
    {
        var client = Client(Create(), new ChatMessage(ChatRole.Assistant, "Created."));
        var id = await StartAsync(client);

        var first = await SendAsync(client, id, "Raise a change request.");

        Assert.Equal(["approval_request", "done"], Types(first));
        Assert.Equal("awaiting_approval", first[^1].Data.GetProperty("status").GetString());
        Assert.Equal("engineer@example.com", first[0].Data.GetProperty("requestedBy").GetString());
        Assert.Equal("Change the seal", first[0].Data.GetProperty("arguments").GetProperty("title").GetString());
        AssertNothingWritten();

        var requestId = first[0].Data.GetProperty("requestId").GetString()!;
        var second = await ReadAsync(await DecideAsync(client, id, (requestId, true)));

        Assert.Equal(["tool_call", "tool_result", "citation", "text", "done"], Types(second));
        Assert.Equal("PLM change request CR-000013", second[2].Data.GetProperty("source").GetString());
        Assert.Single(_plm.Requests, r => r.StartsWith("POST", StringComparison.Ordinal));

        var again = await DecideAsync(client, id, (requestId, true));
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Single(_plm.Requests, r => r.StartsWith("POST", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_rejected_write_never_reaches_the_PLM_system()
    {
        var client = Client(Create(), new ChatMessage(ChatRole.Assistant, "Not created."));
        var id = await StartAsync(client);
        var first = await SendAsync(client, id, "Raise a change request.");
        var requestId = first[0].Data.GetProperty("requestId").GetString()!;

        var second = await ReadAsync(await DecideAsync(client, id, (requestId, false)));

        Assert.Equal(["tool_result", "text", "done"], Types(second));
        Assert.Equal("rejected", second[0].Data.GetProperty("status").GetString());
        AssertNothingWritten();
    }

    [Fact]
    public async Task Only_a_complete_answer_to_the_pending_request_is_accepted()
    {
        var client = Client(Create());
        var id = await StartAsync(client);
        var first = await SendAsync(client, id, "Raise a change request.");
        var requestId = first[0].Data.GetProperty("requestId").GetString()!;

        var message = await client.PostAsJsonAsync($"/api/conversations/{id}/messages", new { message = "Yes, do it." }, Token);
        var none = await DecideAsync(client, id);
        var unknown = await DecideAsync(client, id, ("other", true));
        var twice = await DecideAsync(client, id, (requestId, false), (requestId, true));

        Assert.Equal(HttpStatusCode.Conflict, message.StatusCode);
        Assert.All([none, unknown, twice], r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        AssertNothingWritten();
    }

    [Fact]
    public async Task A_failure_after_an_approval_ends_the_conversation()
    {
        // No reply is scripted for the run after the approval, so the model fails there.
        var client = Client(Create());
        var id = await StartAsync(client);
        var first = await SendAsync(client, id, "Raise a change request.");
        var requestId = first[0].Data.GetProperty("requestId").GetString()!;

        var second = await ReadAsync(await DecideAsync(client, id, (requestId, true)));

        Assert.Equal(["error", "done"], Types(second).TakeLast(2));
        var later = await client.PostAsJsonAsync($"/api/conversations/{id}/messages", new { message = "Again." }, Token);
        Assert.Equal(HttpStatusCode.NotFound, later.StatusCode);
        Assert.Single(_plm.Requests, r => r.StartsWith("POST", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_write_without_a_revision_is_corrected_before_the_user_is_asked()
    {
        var client = Client(Create("incomplete", revision: null), Create(), new ChatMessage(ChatRole.Assistant, "Created."));
        var id = await StartAsync(client);

        var first = await SendAsync(client, id, "Raise a change request.");

        Assert.Equal(["approval_request", "done"], Types(first));
        Assert.Equal("create", first[0].Data.GetProperty("callId").GetString());
        var requestId = first[0].Data.GetProperty("requestId").GetString()!;
        var second = await ReadAsync(await DecideAsync(client, id, (requestId, true)));
        Assert.Equal(["tool_call", "tool_result", "citation", "text", "done"], Types(second));
        Assert.Single(_plm.Requests, r => r.StartsWith("POST", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_model_that_cannot_correct_its_call_is_stopped_and_the_conversation_goes_on()
    {
        var replies = Enumerable.Range(0, ToolApproval.MaxRefusedRounds + 1)
            .Select(i => Create($"incomplete{i}", revision: null))
            .Append(new ChatMessage(ChatRole.Assistant, "Which revision?"));
        var client = Client([.. replies]);
        var id = await StartAsync(client);

        var first = await SendAsync(client, id, "Raise a change request.");
        var second = await SendAsync(client, id, "Revision A.");

        Assert.Equal(["error", "done"], Types(first));
        Assert.Equal(["text", "done"], Types(second));
        Assert.DoesNotContain(_plm.Requests, r => r.StartsWith("POST", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Bad_requests_are_refused()
    {
        var client = Client();
        var id = await StartAsync(client);

        var empty = await client.PostAsJsonAsync($"/api/conversations/{id}/messages", new { message = " " }, Token);
        var unknown = await client.PostAsJsonAsync("/api/conversations/nope/messages", new { message = "Hi" }, Token);
        using var text = new StringContent("{\"message\":\"Hi\"}", Encoding.UTF8, "text/plain");
        var notJson = await client.PostAsync(new Uri($"/api/conversations/{id}/messages", UriKind.Relative), text, Token);
        var deleted = await client.DeleteAsync(new Uri($"/api/conversations/{id}", UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, notJson.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    // Before the human decides, the PLM API is only read, to check the arguments.
    private void AssertNothingWritten() =>
        Assert.All(_plm.Requests, r => Assert.StartsWith("GET ", r, StringComparison.Ordinal));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ChatMessage Call(string callId, string tool, params (string Name, object? Value)[] arguments) =>
        new(ChatRole.Assistant, [new FunctionCallContent(callId, tool, arguments.ToDictionary(a => a.Name, a => a.Value))]);

    private static ChatMessage Create(string callId = "create", string? revision = "A") => Call(
        callId, AgentTools.CreateChangeRequest,
        ("title", "Change the seal"),
        ("description", "The seal leaks."),
        ("priority", "High"),
        ("affectedParts", new[] { new AffectedPart("PUR-30088", revision!) }));

    private static IEnumerable<string> Types(IEnumerable<(string Type, JsonElement Data)> events) => events.Select(e => e.Type);

    private static async Task<string> StartAsync(HttpClient client)
    {
        var response = await client.PostAsync(new Uri("/api/conversations", UriKind.Relative), null, Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("conversationId").GetString()!;
    }

    private static async Task<List<(string Type, JsonElement Data)>> SendAsync(HttpClient client, string id, string message) =>
        await ReadAsync(await client.PostAsJsonAsync($"/api/conversations/{id}/messages", new { message }, Token));

    private static Task<HttpResponseMessage> DecideAsync(
        HttpClient client, string id, params (string RequestId, bool Approved)[] decisions) =>
        client.PostAsJsonAsync(
            $"/api/conversations/{id}/approvals",
            new { decisions = decisions.Select(d => new { requestId = d.RequestId, approved = d.Approved }) },
            Token);

    private static async Task<List<(string Type, JsonElement Data)>> ReadAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType!.MediaType);
        var stream = await response.Content.ReadAsStreamAsync(Token);
        var events = new List<(string, JsonElement)>();
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(Token))
        {
            events.Add((item.EventType, JsonSerializer.Deserialize<JsonElement>(item.Data)));
        }

        return events;
    }

    private HttpClient Client(params ChatMessage[] replies)
    {
        var model = new ScriptedChatClient(replies);
        var root = new WebApplicationFactory<Program>();
        var factory = root.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Rag", "Server=unused");
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IChatClient>(model);
                services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(new FixedEmbeddings());
                services.AddSingleton<IChunkStore>(new FakeChunkStore());
                services.AddHttpClient<PlmClient>().ConfigurePrimaryHttpMessageHandler(() => new Forward(_plm));
            });
        });
        _disposables.Add(factory);
        _disposables.Add(root);
        _disposables.Add(model);
        return factory.CreateClient();
    }

    // The search checks the number of dimensions against the configuration.
    private sealed class FixedEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
    {
        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(values.Select(_ => new Embedding<float>(new float[1024]))));

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private sealed class FakePlm : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
            var post = request.Method == HttpMethod.Post;
            var json = post
                ? """{"Number":"CR-000013","Title":"Change the seal","Status":"New","Priority":"High"}"""
                : """{"value":[{"Id":1,"Number":"PUR-30088","Revision":"A","Name":"Seal","Type":"Purchased","State":"Released","UnitOfMeasure":"pcs"}]}""";
            return Task.FromResult(new HttpResponseMessage(post ? HttpStatusCode.Created : HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }

    // The client factory disposes its handlers; the recorder outlives them.
    private sealed class Forward(FakePlm plm) : HttpMessageHandler
    {
        private readonly HttpMessageInvoker _invoker = new(plm, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            _invoker.SendAsync(request, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _invoker.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
