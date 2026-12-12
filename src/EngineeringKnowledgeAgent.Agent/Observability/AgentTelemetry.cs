using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Observability;

/// <summary>
/// What the agent measures beyond the standard spans and metrics of the model and tool calls. Tags carry
/// only names and outcomes, never prompts, arguments or results.
/// </summary>
public static class AgentTelemetry
{
    public const string SourceName = "EngineeringKnowledgeAgent.Agent";

    private static readonly Meter Meter = new(SourceName);

    private static readonly Counter<long> ToolCalls =
        Meter.CreateCounter<long>("agent.tool.calls", "{call}", "Tool calls the agent ran.");

    private static readonly Histogram<double> ToolDuration =
        Meter.CreateHistogram<double>("agent.tool.duration", "s", "Duration of a tool call.");

    private static readonly Counter<long> Approvals =
        Meter.CreateCounter<long>("agent.tool.approvals", "{decision}", "Decisions of users about write calls.");

    private static readonly Counter<double> Cost =
        Meter.CreateCounter<double>("agent.cost", "{USD}", "Estimated cost of the model calls, at list prices.");

    internal static async ValueTask<object?> InvokeToolAsync(
        FunctionInvocationContext context, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var outcome = "error";
        try
        {
            var result = await context.Function.InvokeAsync(context.Arguments, cancellationToken).ConfigureAwait(false);

            // The tools report a failure as a result with "error".
            outcome = result is JsonElement { ValueKind: JsonValueKind.Object } json && json.TryGetProperty("error", out _)
                ? "error"
                : "ok";
            return result;
        }
        finally
        {
            var tags = new TagList { { "gen_ai.tool.name", context.Function.Name }, { "outcome", outcome } };
            ToolCalls.Add(1, tags);
            ToolDuration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds, tags);
        }
    }

    internal static void Decided(string tool, bool approved) => Approvals.Add(
        1,
        new KeyValuePair<string, object?>("gen_ai.tool.name", tool),
        new KeyValuePair<string, object?>("decision", approved ? "approved" : "rejected"));

    internal static void Spent(string model, double dollars) =>
        Cost.Add(dollars, new KeyValuePair<string, object?>("gen_ai.request.model", model));
}
