using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EngineeringKnowledgeAgent.Agent.Observability;
using EngineeringKnowledgeAgent.Evals.Dataset;
using EngineeringKnowledgeAgent.Evals.Judging;
using EngineeringKnowledgeAgent.Evals.Metrics;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Evals.Reporting;

public sealed record TokenCount(long Input, long Output)
{
    public static TokenCount From(UsageDetails usage)
    {
        ArgumentNullException.ThrowIfNull(usage);

        return new TokenCount(usage.InputTokenCount ?? 0, usage.OutputTokenCount ?? 0);
    }

    public double Cost(ModelPrice? price) => price?.Estimate(
        new UsageDetails { InputTokenCount = Input, OutputTokenCount = Output }) ?? 0;
}

/// <summary>What happened in one case. A value stays null when it was not measured.</summary>
public sealed class CaseResult
{
    public required string Id { get; init; }

    public required CaseCategory Category { get; init; }

    public required string Question { get; init; }

    /// <summary>Share of the expected sources among the search results.</summary>
    public double? Recall { get; set; }

    public IReadOnlyList<string> MissingSources { get; set; } = [];

    public string? Answer { get; set; }

    public IReadOnlyList<string> ToolCalls { get; set; } = [];

    /// <summary>Null when the agent did not run; empty when its calls were right.</summary>
    public IReadOnlyList<string>? ToolProblems { get; set; }

    public Citations? Citations { get; set; }

    public Verdict? Verdict { get; set; }

    /// <summary>Time the agent needed, without retrieval and judge.</summary>
    public double? Seconds { get; set; }

    public TokenCount? AgentTokens { get; set; }

    public TokenCount? JudgeTokens { get; set; }

    public string? Error { get; set; }
}

/// <summary>What was evaluated, so that two reports can be compared.</summary>
public sealed record RunSettings(
    DateTimeOffset StartedAt,
    int DatasetVersion,
    int TopK,
    string EmbeddingModel,
    string? AgentModel,
    string? JudgeModel);

/// <summary>A rate is null when no case measured it.</summary>
public sealed record EvalSummary(
    int Cases,
    int Errors,
    double? RetrievalHitRate,
    double? RecallAtK,
    double? ToolCallCorrectness,
    double? Groundedness,
    double? CitationAccuracy,
    double? AnswerCorrectness,
    double? MeanSeconds,
    double? P95Seconds,
    TokenCount AgentTokens,
    TokenCount JudgeTokens,
    double CostUsd);

public sealed record EvalReport(RunSettings Settings, EvalSummary Summary, IReadOnlyList<CaseResult> Cases)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>
    /// Sums up the cases. A case with an error counts as failed for tool calls, groundedness and correctness
    /// if those were to be measured, so that a crash cannot improve a rate.
    /// </summary>
    public static EvalReport Create(
        RunSettings settings, IReadOnlyList<CaseResult> cases, ModelPrice? agentPrice = null, ModelPrice? judgePrice = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(cases);

        var recalls = cases.Where(c => c.Recall.HasValue).Select(c => c.Recall!.Value).ToList();
        var times = cases.Where(c => c.Seconds.HasValue).Select(c => c.Seconds!.Value).Order().ToList();
        var agentTokens = Sum(cases.Select(c => c.AgentTokens));
        var judgeTokens = Sum(cases.Select(c => c.JudgeTokens));
        var cited = cases.Sum(c => c.Citations?.Total ?? 0);
        var invalid = cases.Sum(c => c.Citations?.Invalid.Count ?? 0);
        var summary = new EvalSummary(
            cases.Count,
            cases.Count(c => c.Error is not null),
            Mean(recalls.Select(r => r > 0 ? 1.0 : 0)),
            Mean(recalls),
            settings.AgentModel is null ? null : Mean(cases.Select(c => c.ToolProblems is { Count: 0 } && c.Error is null ? 1.0 : 0)),
            settings.JudgeModel is null ? null : Mean(cases.Select(c => c.Verdict?.Grounded == true ? 1.0 : 0)),
            cited == 0 ? null : (double)(cited - invalid) / cited,
            settings.JudgeModel is null ? null : Mean(cases.Select(c => c.Verdict?.Correct == true ? 1.0 : 0)),
            Mean(times),
            // Nearest rank.
            times.Count == 0 ? null : times[(int)Math.Ceiling(0.95 * times.Count) - 1],
            agentTokens,
            judgeTokens,
            agentTokens.Cost(agentPrice) + judgeTokens.Cost(judgePrice));
        return new EvalReport(settings, summary, cases);
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public string ToMarkdown()
    {
        var text = new StringBuilder();
        text.AppendLine("# Eval report").AppendLine();
        Line(text, $"{Settings.StartedAt:yyyy-MM-dd HH:mm} UTC, dataset version {Settings.DatasetVersion}");
        text.AppendLine().AppendLine("| Setting | Value |").AppendLine("|---|---|");
        Line(text, $"| Agent model | {Settings.AgentModel ?? "not run"} |");
        Line(text, $"| Judge model | {Settings.JudgeModel ?? "not run"} |");
        Line(text, $"| Embedding model | {Settings.EmbeddingModel} |");
        if (Settings.JudgeModel is not null && Settings.JudgeModel == Settings.AgentModel)
        {
            text.AppendLine().AppendLine("> The judge is the same model as the agent, so it grades its own answers.");
        }

        text.AppendLine().AppendLine("## Summary").AppendLine().AppendLine("| Metric | Value |").AppendLine("|---|---|");
        Line(text, $"| Cases (errors) | {Summary.Cases} ({Summary.Errors}) |");
        Line(text, $"| Retrieval hit rate @{Settings.TopK} | {Percent(Summary.RetrievalHitRate)} |");
        Line(text, $"| Recall@{Settings.TopK} | {Percent(Summary.RecallAtK)} |");
        Line(text, $"| Tool-call correctness | {Percent(Summary.ToolCallCorrectness)} |");
        Line(text, $"| Groundedness | {Percent(Summary.Groundedness)} |");
        Line(text, $"| Citations of a returned source | {Percent(Summary.CitationAccuracy)} |");
        Line(text, $"| Answer correctness | {Percent(Summary.AnswerCorrectness)} |");
        Line(text, $"| Latency per case, mean / p95 | {Seconds(Summary.MeanSeconds)} / {Seconds(Summary.P95Seconds)} |");
        Line(text, $"| Agent tokens, input / output | {Summary.AgentTokens.Input} / {Summary.AgentTokens.Output} |");
        Line(text, $"| Judge tokens, input / output | {Summary.JudgeTokens.Input} / {Summary.JudgeTokens.Output} |");
        Line(text, $"| Estimated cost of the run | ${Summary.CostUsd:0.0000} |");

        var failed = Cases.Where(Failed).ToList();
        if (failed.Count > 0)
        {
            text.AppendLine().AppendLine("## Failed cases").AppendLine().AppendLine("| Case | Problems |").AppendLine("|---|---|");
            foreach (var result in failed)
            {
                Line(text, $"| {result.Id} | {Cell(string.Join("; ", Problems(result)))} |");
            }
        }

        return text.ToString();
    }

    private static bool Failed(CaseResult result) => Problems(result).Any();

    private static IEnumerable<string> Problems(CaseResult result)
    {
        if (result.Error is not null)
        {
            yield return $"error: {result.Error}";
        }

        foreach (var quote in result.MissingSources)
        {
            yield return $"not retrieved: {quote}";
        }

        foreach (var problem in result.ToolProblems ?? [])
        {
            yield return problem;
        }

        foreach (var citation in result.Citations?.Invalid.Distinct() ?? [])
        {
            yield return $"cites a source no tool returned: [{citation}]";
        }

        if (result.Verdict is { } verdict && !(verdict.Grounded && verdict.Correct))
        {
            var what = !verdict.Grounded ? (!verdict.Correct ? "not grounded, not correct" : "not grounded") : "not correct";
            yield return $"{what}: {verdict.Reason}";
        }
    }

    // Model output and document quotes must not break the table or become markup.
    private static string Cell(string value) => value
        .ReplaceLineEndings(" ")
        .Replace("|", "\\|", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal);

    private static TokenCount Sum(IEnumerable<TokenCount?> counts) => counts.Aggregate(
        new TokenCount(0, 0), (sum, c) => new TokenCount(sum.Input + (c?.Input ?? 0), sum.Output + (c?.Output ?? 0)));

    private static double? Mean(IEnumerable<double> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? null : list.Average();
    }

    private static string Percent(double? rate) => rate is { } r ? Invariant($"{r * 100:0.0} %") : "–";

    private static string Seconds(double? seconds) => seconds is { } s ? Invariant($"{s:0.0} s") : "–";

    private static string Invariant(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);

    private static void Line(StringBuilder text, FormattableString line) => text.AppendLine(Invariant(line));
}
