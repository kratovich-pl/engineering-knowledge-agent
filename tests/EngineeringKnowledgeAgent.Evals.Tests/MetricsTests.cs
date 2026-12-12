using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Observability;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Evals.Dataset;
using EngineeringKnowledgeAgent.Evals.Judging;
using EngineeringKnowledgeAgent.Evals.Metrics;
using EngineeringKnowledgeAgent.Evals.Reporting;
using EngineeringKnowledgeAgent.Rag.Search;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Evals.Tests;

public sealed class MetricsTests
{
    [Fact]
    public void A_source_is_found_by_its_quote_or_an_alternative_in_the_named_document()
    {
        ExpectedSource[] expected =
        [
            new() { Document = "a.md", Quote = "isolate  the pump" },
            new() { Document = "a.md", Quote = "not there", Alternatives = [new() { Document = "b.md", Quote = "95 Nm" }] },
            new() { Document = "c.md", Quote = "isolate the pump" },
        ];
        SearchResult[] results =
        [
            new(1, "First isolate\nthe pump.", 0.1, new Citation("a.md", "A")),
            new(2, "Tighten to 95 Nm.", 0.2, new Citation("b.md", "B")),
        ];

        Assert.Equal(["isolate the pump"], RetrievalScorer.Missing(expected, results));
    }

    [Theory]
    [InlineData("get_part", """{"number": "pur-30001"}""", true)]
    [InlineData("get_part", """{"number": "PUR-30002"}""", false)]
    [InlineData("get_bom", """{"number": "PUR-30001"}""", false)]
    public void A_call_matches_by_tool_and_listed_arguments(string tool, string arguments, bool passes)
    {
        ExpectedToolCall[] expected = [new() { Tool = "get_part", Arguments = new() { ["number"] = "PUR-30001" } }];

        var problems = ToolCallScorer.Problems(expected, [Call(tool, arguments)]);

        Assert.Equal(passes, problems.Count == 0);
    }

    [Fact]
    public void Affected_parts_are_compared_as_a_set_and_an_extra_write_fails()
    {
        var golden = GoldenDataset.Parse("""
            cases:
              - id: x
                toolCalls:
                  - tool: create_change_request
                    arguments:
                      affectedParts:
                        - { number: A, revision: A }
                        - { number: B, revision: A }
            """).Cases[0].ToolCalls;
        var write = Call(
            AgentTools.CreateChangeRequest,
            """{"affectedParts": [{"number": "B", "revision": "A"}, {"number": "A", "revision": "A"}]}""");
        var read = Call(AgentTools.GetPart, """{"number": "A"}""");

        Assert.Empty(ToolCallScorer.Problems(golden, [read, write]));
        Assert.Single(ToolCallScorer.Problems(golden, [write, write]));
        Assert.Single(ToolCallScorer.Problems([], [write]));
    }

    [Theory]
    [InlineData("no JSON")]
    [InlineData("""{"grounded": true}""")]
    public void An_incomplete_verdict_is_an_error(string reply) =>
        Assert.ThrowsAny<JsonException>(() => Judge.Parse(reply));

    [Fact]
    public void The_summary_counts_an_error_as_a_failure_and_prices_the_tokens()
    {
        var good = Result("good");
        good.Recall = 0.5;
        good.ToolProblems = [];
        good.Verdict = new Verdict(true, true, "ok");
        good.Seconds = 2;
        good.Citations = new Citations(4, ["x"]);
        good.AgentTokens = new TokenCount(1_000_000, 0);
        var broken = Result("broken");
        broken.Error = "boom | <b>";
        var settings = new RunSettings(DateTimeOffset.UnixEpoch, 1, 5, "embed", "agent", "judge");

        var report = EvalReport.Create(settings, [good, broken], new ModelPrice { Input = 3 });

        Assert.Equal(0.5, report.Summary.ToolCallCorrectness);
        Assert.Equal(0.5, report.Summary.Groundedness);
        Assert.Equal(0.75, report.Summary.CitationAccuracy);
        Assert.Equal(1, report.Summary.RetrievalHitRate);
        Assert.Equal(0.5, report.Summary.RecallAtK);
        Assert.Equal(3, report.Summary.CostUsd);
        Assert.Contains("| broken | error: boom \\| &lt;b> |", report.ToMarkdown(), StringComparison.Ordinal);
        Assert.Contains("\"category\": \"docs\"", report.ToJson(), StringComparison.Ordinal);
    }

    private static CaseResult Result(string id) => new() { Id = id, Category = CaseCategory.Docs, Question = "?" };

    private static FunctionCallContent Call(string tool, string arguments) =>
        new(Guid.NewGuid().ToString(), tool, JsonSerializer.Deserialize<Dictionary<string, object?>>(arguments));
}
