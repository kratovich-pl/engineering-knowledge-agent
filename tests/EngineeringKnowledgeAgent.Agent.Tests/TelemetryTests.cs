using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using EngineeringKnowledgeAgent.Agent.Chat;
using EngineeringKnowledgeAgent.Agent.Observability;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Rag.Search;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Tests;

public sealed class TelemetryTests
{
    [Fact]
    public async Task A_question_is_traced_and_measured_without_its_text()
    {
        var token = TestContext.Current.CancellationToken;
        using var root = new Activity("test");
        var spans = new ConcurrentQueue<Activity>();
        using var activities = new ActivityListener
        {
            ShouldListenTo = source => source.Name.StartsWith("EngineeringKnowledgeAgent.", StringComparison.Ordinal),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Enqueue,
        };
        ActivitySource.AddActivityListener(activities);

        // Other tests run at the same time: only what belongs to the trace of this test counts.
        var measured = new ConcurrentQueue<(string Name, double Value)>();
        root.Start();
        var trace = root.TraceId;
        using var meters = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == AgentTelemetry.SourceName)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            },
        };
        meters.SetMeasurementEventCallback<long>((i, value, _, _) => Record(i.Name, value));
        meters.SetMeasurementEventCallback<double>((i, value, _, _) => Record(i.Name, value));
        meters.Start();

        using var unusedPlm = new HttpClient { BaseAddress = new Uri("http://localhost:1/") };
        using var harness = new ToolHarness(() => unusedPlm);
        var call = new FunctionCallContent("1", AgentTools.SearchDocs, new Dictionary<string, object?> { ["query"] = "secret" });
        using var model = new ScriptedChatClient(
            new ChatMessage(ChatRole.Assistant, [call]),
            new ChatMessage(ChatRole.Assistant, [new TextContent("Done."), new UsageContent(
                new UsageDetails { InputTokenCount = 1000, OutputTokenCount = 100 })]));
        var settings = new ChatSettings { Provider = ChatSettings.Anthropic, Model = "priced" };
        var agent = EngineeringAgent.Create(model, settings, harness.Tools, new ModelPrice { Input = 4, Output = 20 });

        await foreach (var _ in agent.RunStreamingAsync("secret question", cancellationToken: token))
        {
        }

        var own = spans.Where(s => s.TraceId == trace).ToList();
        Assert.Single(own, s => s.DisplayName.StartsWith("invoke_agent", StringComparison.Ordinal));
        Assert.Equal(2, own.Count(s => s.GetTagItem("gen_ai.operation.name") as string == "chat"));
        Assert.Single(own, s => s.GetTagItem("gen_ai.operation.name") as string == "execute_tool");
        Assert.Single(own, s => s.Source.Name == DocumentSearch.SourceName && s.OperationName == "vector_search");
        Assert.DoesNotContain(own.SelectMany(s => s.TagObjects), t => $"{t.Value}".Contains("secret", StringComparison.Ordinal));
        Assert.Single(measured, m => m.Name == "agent.tool.calls");
        Assert.Equal(0.006, measured.Where(m => m.Name == "agent.cost").Sum(m => m.Value), 6);

        void Record(string name, double value)
        {
            if (Activity.Current?.TraceId == trace)
            {
                measured.Enqueue((name, value));
            }
        }
    }
}
