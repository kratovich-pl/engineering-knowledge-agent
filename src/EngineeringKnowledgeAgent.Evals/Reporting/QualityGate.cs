using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EngineeringKnowledgeAgent.Evals.Reporting;

/// <summary>One threshold held against a run. <see cref="Actual"/> is null when the run did not measure it.</summary>
public sealed record GateCheck(string Metric, double? Actual, double Limit, bool Passed);

/// <summary>The thresholds a run has to meet; see <c>evals/README.md</c>. A missing property is not checked.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QualityGate
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public double? RetrievalHitRate { get; init; }

    public double? RecallAtK { get; init; }

    public double? ToolCallCorrectness { get; init; }

    public double? Groundedness { get; init; }

    public double? CitationAccuracy { get; init; }

    public double? AnswerCorrectness { get; init; }

    public int? MaxErrors { get; init; }

    public static QualityGate Parse(string json)
    {
        var gate = JsonSerializer.Deserialize<QualityGate>(json, Json) ?? throw new JsonException("The gate is empty.");
        double?[] rates =
        [
            gate.RetrievalHitRate, gate.RecallAtK, gate.ToolCallCorrectness,
            gate.Groundedness, gate.CitationAccuracy, gate.AnswerCorrectness,
        ];
        if (rates.All(r => r is null))
        {
            throw new JsonException("The gate has no metric threshold.");
        }

        if (rates.Any(r => r is < 0 or > 1) || gate.MaxErrors < 0)
        {
            throw new JsonException("A rate is between 0 and 1, and maxErrors is not negative.");
        }

        return gate;
    }

    /// <summary>A metric with a threshold that the run did not measure fails, so that a gate cannot pass empty.</summary>
    public IReadOnlyList<GateCheck> Check(EvalSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var checks = new List<GateCheck>();
        void Minimum(string metric, double? actual, double? limit)
        {
            if (limit is { } minimum)
            {
                // A mean such as 21 of 25 must not miss a threshold of 0.84 by a rounding error.
                checks.Add(new GateCheck(metric, actual, minimum, actual >= minimum - 1e-9));
            }
        }

        Minimum("Retrieval hit rate", summary.RetrievalHitRate, RetrievalHitRate);
        Minimum("Recall", summary.RecallAtK, RecallAtK);
        Minimum("Tool-call correctness", summary.ToolCallCorrectness, ToolCallCorrectness);
        Minimum("Groundedness", summary.Groundedness, Groundedness);
        Minimum("Citations of a returned source", summary.CitationAccuracy, CitationAccuracy);
        Minimum("Answer correctness", summary.AnswerCorrectness, AnswerCorrectness);
        if (MaxErrors is { } errors)
        {
            checks.Add(new GateCheck(ErrorsMetric, summary.Errors, errors, summary.Errors <= errors));
        }

        return checks;
    }

    public static string ToMarkdown(IReadOnlyList<GateCheck> checks)
    {
        ArgumentNullException.ThrowIfNull(checks);

        var text = new StringBuilder();
        text.AppendLine(checks.All(c => c.Passed) ? "## Quality gate: passed" : "## Quality gate: failed")
            .AppendLine().AppendLine("| Metric | Value | Threshold | Result |").AppendLine("|---|---|---|---|");
        foreach (var check in checks)
        {
            var count = check.Metric == ErrorsMetric;
            var value = check.Actual is { } actual ? Format(actual, count) : "not measured";
            var limit = (count ? "at most " : "at least ") + Format(check.Limit, count);
            text.AppendLine(CultureInfo.InvariantCulture, $"| {check.Metric} | {value} | {limit} | {(check.Passed ? "pass" : "**fail**")} |");
        }

        return text.ToString();
    }

    private const string ErrorsMetric = "Cases with an error";

    private static string Format(double value, bool count) => count
        ? value.ToString("0", CultureInfo.InvariantCulture)
        : (value * 100).ToString("0.0", CultureInfo.InvariantCulture) + " %";
}
