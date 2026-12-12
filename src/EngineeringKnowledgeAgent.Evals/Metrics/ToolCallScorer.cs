using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Evals.Dataset;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Evals.Metrics;

/// <summary>Compares the calls the agent made with those a case expects; see <c>evals/README.md</c>.</summary>
public static class ToolCallScorer
{
    /// <summary>What is wrong with the calls; empty when the case passes.</summary>
    public static IReadOnlyList<string> Problems(
        IReadOnlyList<ExpectedToolCall> expected, IReadOnlyList<FunctionCallContent> actual)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);

        var problems = new List<string>();
        var unused = actual.ToList();
        foreach (var call in expected)
        {
            var match = unused.FindIndex(a => Matches(call, a));
            if (match >= 0)
            {
                unused.RemoveAt(match);
            }
            else
            {
                problems.Add($"missing call {call.Tool} {JsonSerializer.Serialize(call.Arguments)}");
            }
        }

        // Additional reading is fine; a write nobody expects is not.
        problems.AddRange(unused
            .Where(a => a.Name == AgentTools.CreateChangeRequest)
            .Select(a => $"unexpected call {a.Name} {JsonSerializer.Serialize(a.Arguments)}"));
        return problems;
    }

    private static bool Matches(ExpectedToolCall expected, FunctionCallContent actual) =>
        expected.Tool == actual.Name
        && expected.Arguments.All(argument =>
            actual.Arguments is not null
            && actual.Arguments.TryGetValue(argument.Key, out var value)
            && Matches(JsonSerializer.SerializeToElement(argument.Value), JsonSerializer.SerializeToElement(value)));

    private static bool Matches(JsonElement expected, JsonElement actual)
    {
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                return actual.ValueKind == JsonValueKind.Object
                    && expected.EnumerateObject().All(e => actual.EnumerateObject().Any(
                        a => string.Equals(a.Name, e.Name, StringComparison.OrdinalIgnoreCase) && Matches(e.Value, a.Value)));
            case JsonValueKind.Array:
                if (actual.ValueKind != JsonValueKind.Array || actual.GetArrayLength() != expected.GetArrayLength())
                {
                    return false;
                }

                // The order does not matter.
                var rest = actual.EnumerateArray().ToList();
                foreach (var item in expected.EnumerateArray())
                {
                    var index = rest.FindIndex(a => Matches(item, a));
                    if (index < 0)
                    {
                        return false;
                    }

                    rest.RemoveAt(index);
                }

                return true;
            default:
                return string.Equals(expected.ToString().Trim(), actual.ToString().Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
