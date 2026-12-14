using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using EngineeringKnowledgeAgent.Agent.Observability;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Tools;

/// <summary>
/// The approval requests one run ended with, and by call id why some of them are bound to fail.
/// </summary>
public sealed record ApprovalBatch(
    IReadOnlyList<ToolApprovalRequestContent> Requests, IReadOnlyDictionary<string, string> Problems)
{
    public static ApprovalBatch Empty { get; } = new([], new Dictionary<string, string>(StringComparer.Ordinal));

    /// <summary>The requests a person has to decide about.</summary>
    public IEnumerable<ToolApprovalRequestContent> ForUser => Requests.Where(
        r => r.ToolCall is FunctionCallContent call && ToolApproval.NeedsUser(call) && !Problems.ContainsKey(call.CallId));
}

/// <summary>
/// Answers the approval requests a run of the agent ends with. A client sends the returned message in the next
/// run of the same session; without it, no tool that requires approval is invoked.
/// </summary>
public static class ToolApproval
{
    private static readonly string[] ReadOnlyTools =
        [AgentTools.SearchDocs, AgentTools.GetPart, AgentTools.GetBom, AgentTools.WhereUsed];

    private static readonly JsonSerializerOptions Readable = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = true,
    };

    /// <summary>Whether a person has to decide about the call: true for every tool not known to only read.</summary>
    public static bool NeedsUser(FunctionCallContent call)
    {
        ArgumentNullException.ThrowIfNull(call);

        return !ReadOnlyTools.Contains(call.Name, StringComparer.Ordinal);
    }

    /// <summary>How often in a row a client lets the model correct refused arguments before it stops.</summary>
    public const int MaxRefusedRounds = 3;

    /// <summary>
    /// Checks the calls that can change data before anyone is asked about them, with
    /// <paramref name="findProblem"/> (see <see cref="AgentTools.FindProblemAsync"/>).
    /// </summary>
    public static async Task<ApprovalBatch> ReviewAsync(
        IEnumerable<ToolApprovalRequestContent> requests,
        Func<FunctionCallContent, CancellationToken, Task<string?>> findProblem,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(findProblem);

        List<ToolApprovalRequestContent> all = [.. requests];
        Dictionary<string, string> problems = new(StringComparer.Ordinal);
        foreach (var request in all)
        {
            if (request.ToolCall is FunctionCallContent call && NeedsUser(call)
                && await findProblem(call, cancellationToken).ConfigureAwait(false) is { } problem)
            {
                problems[call.CallId] = problem;
            }
        }

        return new ApprovalBatch(all, problems);
    }

    /// <summary>
    /// Asks <paramref name="approve"/> about every call that can change data, except those the review found bound
    /// to fail: they are refused, and the model is told why. A response with such a call also
    /// turns the read-only calls next to it into requests; those are approved without asking.
    /// </summary>
    public static async Task<ChatMessage> RespondAsync(
        ApprovalBatch batch,
        Func<FunctionCallContent, CancellationToken, ValueTask<bool>> approve,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(approve);

        List<AIContent> responses = [];
        foreach (var request in batch.Requests)
        {
            var approved = false;
            var reason = "The user rejected this call.";
            if (request.ToolCall is FunctionCallContent call)
            {
                if (batch.Problems.TryGetValue(call.CallId, out var problem))
                {
                    reason = $"The user was not asked, because the call would fail: {problem} "
                        + "Correct the arguments and call the tool again.";
                }
                else if (NeedsUser(call))
                {
                    approved = await approve(call, cancellationToken).ConfigureAwait(false);
                    AgentTelemetry.Decided(call.Name, approved);
                }
                else
                {
                    approved = true;
                }
            }

            responses.Add(request.CreateResponse(approved, approved ? null : reason));
        }

        return new ChatMessage(ChatRole.User, responses);
    }

    /// <summary>
    /// The call as shown to the person who decides: every argument as JSON, so that text written by the model
    /// cannot add lines or control characters that imitate the prompt.
    /// </summary>
    public static string Describe(FunctionCallContent call)
    {
        ArgumentNullException.ThrowIfNull(call);

        return $"{call.Name} {JsonSerializer.Serialize(call.Arguments, Readable)}";
    }
}
