using System.Text.Json;
using EngineeringKnowledgeAgent.Evals.Reporting;

namespace EngineeringKnowledgeAgent.Evals.Tests;

public sealed class QualityGateTests
{
    private static readonly EvalSummary Retrieval = new(
        25, 0, 0.84, Enumerable.Repeat(1.0, 21).Concat(Enumerable.Repeat(0.0, 4)).Average(),
        null, null, null, null, null, null, new TokenCount(0, 0), new TokenCount(0, 0), 0);

    [Theory]
    [InlineData("""{"retrievalHitRate": 0.84, "recallAtK": 0.84, "maxErrors": 0}""", true)]
    [InlineData("""{"retrievalHitRate": 0.85}""", false)]
    [InlineData("""{"retrievalHitRate": 0.8, "groundedness": 0}""", false)]
    public void A_run_passes_only_when_every_threshold_is_measured_and_met(string json, bool passes) =>
        Assert.Equal(passes, QualityGate.Parse(json).Check(Retrieval).All(c => c.Passed));

    [Fact]
    public void Too_many_errors_fail_the_gate()
    {
        var checks = QualityGate.Parse("""{"recallAtK": 0.5, "maxErrors": 1}""").Check(Retrieval with { Errors = 2 });

        Assert.False(Assert.Single(checks, c => !c.Passed).Passed);
        var markdown = QualityGate.ToMarkdown(checks);
        Assert.Contains("## Quality gate: failed", markdown, StringComparison.Ordinal);
        Assert.Contains("| Cases with an error | 2 | at most 1 | **fail** |", markdown, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"maxErrors": 0}""")]
    [InlineData("""{"groundednes": 0.9}""")]
    [InlineData("""{"groundedness": 95}""")]
    public void A_gate_that_would_check_nothing_or_the_wrong_thing_is_rejected(string json) =>
        Assert.Throws<JsonException>(() => QualityGate.Parse(json));

    [Theory]
    [InlineData("gate-retrieval.json")]
    [InlineData("gate-agent.json")]
    public void The_committed_gates_can_be_read(string file)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "evals", file)))
        {
            directory = directory.Parent ?? throw new FileNotFoundException(file);
        }

        Assert.NotNull(QualityGate.Parse(File.ReadAllText(Path.Combine(directory.FullName, "evals", file))));
    }
}
