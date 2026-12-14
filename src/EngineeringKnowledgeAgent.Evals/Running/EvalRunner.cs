using System.Diagnostics;
using System.Text;
using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Evals.Dataset;
using EngineeringKnowledgeAgent.Evals.Judging;
using EngineeringKnowledgeAgent.Evals.Metrics;
using EngineeringKnowledgeAgent.Evals.Reporting;
using EngineeringKnowledgeAgent.Rag.Search;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Evals.Running;

/// <summary>
/// Runs one case: retrieval with the question as query, then the agent in a new session, then the judge.
/// Without an agent only retrieval is measured. A failure is recorded in the result, so the run goes on.
/// </summary>
public sealed class EvalRunner(
    Func<string, CancellationToken, Task<IReadOnlyList<SearchResult>>> search, AIAgent? agent = null, Judge? judge = null,
    AgentTools? tools = null)
{
    // A run ends with approval requests; more rounds than this means the model keeps asking.
    private const int MaxApprovalRounds = 4;

    public async Task<CaseResult> RunAsync(GoldenCase golden, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(golden);

        var result = new CaseResult { Id = golden.Id, Category = golden.Category, Question = golden.Question };
        try
        {
            if (golden.Sources.Count > 0)
            {
                var passages = await search(golden.Question, cancellationToken).ConfigureAwait(false);
                result.MissingSources = RetrievalScorer.Missing(golden.Sources, passages);
                result.Recall = (double)(golden.Sources.Count - result.MissingSources.Count) / golden.Sources.Count;
            }

            if (agent is not null)
            {
                var toolResults = await AskAsync(agent, FindProblemAsync, golden, result, cancellationToken).ConfigureAwait(false);
                if (judge is not null)
                {
                    var judgement = await judge.GradeAsync(
                        golden.Question, golden.Answer, toolResults, result.Answer!, cancellationToken).ConfigureAwait(false);
                    result.Verdict = judgement.Verdict;
                    result.JudgeTokens = TokenCount.From(judgement.Usage);
                }
            }
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            // Any failure of one case, whatever the provider throws, must not lose the results of the others.
            result.Error = $"{e.GetType().Name}: {e.Message}";
        }

        return result;
    }

    private Task<string?> FindProblemAsync(FunctionCallContent call, CancellationToken cancellationToken) =>
        tools?.FindProblemAsync(call, cancellationToken) ?? Task.FromResult<string?>(null);

    // Returns the calls and their results as text, which is what the judge checks the answer against.
    private static async Task<string> AskAsync(
        AIAgent agent,
        Func<FunctionCallContent, CancellationToken, Task<string?>> findProblem,
        GoldenCase golden, CaseResult result, CancellationToken cancellationToken)
    {
        var calls = new List<FunctionCallContent>();
        var results = new Dictionary<string, string>(StringComparer.Ordinal);
        var usage = new UsageDetails();
        var started = Stopwatch.GetTimestamp();

        var session = await agent.CreateSessionAsync(cancellationToken).ConfigureAwait(false);
        var message = new ChatMessage(ChatRole.User, golden.Question);
        for (var round = 0; ; round++)
        {
            var response = await agent.RunAsync(message, session, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (response.Usage is { } used)
            {
                usage.Add(used);
            }

            var contents = response.Messages.SelectMany(m => m.Contents).ToList();
            var requests = contents.OfType<ToolApprovalRequestContent>().ToList();

            // A call appears as a request for approval and again when it is answered.
            foreach (var call in contents.OfType<FunctionCallContent>()
                .Concat(requests.Select(r => r.ToolCall).OfType<FunctionCallContent>()))
            {
                if (calls.All(c => c.CallId != call.CallId))
                {
                    calls.Add(call);
                }
            }

            foreach (var output in contents.OfType<FunctionResultContent>())
            {
                results[output.CallId] = output.Result is string text ? text : JsonSerializer.Serialize(output.Result);
            }

            result.Answer = response.Text;
            if (requests.Count == 0)
            {
                break;
            }

            if (round == MaxApprovalRounds)
            {
                throw new InvalidOperationException("The agent keeps asking for approval.");
            }

            // A write that the case does not expect is rejected.
            var batch = await ToolApproval.ReviewAsync(requests, findProblem, cancellationToken).ConfigureAwait(false);
            message = await ToolApproval.RespondAsync(
                batch,
                (_, _) => ValueTask.FromResult(golden.Approval == ApprovalDecision.Approve),
                cancellationToken).ConfigureAwait(false);
        }

        result.Seconds = Stopwatch.GetElapsedTime(started).TotalSeconds;
        result.AgentTokens = TokenCount.From(usage);
        result.ToolCalls = calls.Select(c => $"{c.Name} {JsonSerializer.Serialize(c.Arguments)}").ToList();
        result.ToolProblems = ToolCallScorer.Problems(golden.ToolCalls, calls);
        result.Citations = CitationScorer.Check(result.Answer!, results.Values);

        var transcript = new StringBuilder();
        foreach (var call in calls)
        {
            transcript.Append(call.Name).Append(' ').AppendLine(JsonSerializer.Serialize(call.Arguments));
            transcript.AppendLine(results.GetValueOrDefault(call.CallId, "(no result)"));
        }

        return transcript.ToString();
    }
}
