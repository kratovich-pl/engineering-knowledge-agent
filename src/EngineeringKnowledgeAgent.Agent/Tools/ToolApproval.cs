using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using EngineeringKnowledgeAgent.Agent.Observability;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Tools;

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

    /// <summary>
    /// Asks <paramref name="approve"/> about every call that can change data. A response with such a call also
    /// turns the read-only calls next to it into requests; those are approved without asking.
    /// </summary>
    public static async Task<ChatMessage> RespondAsync(
        IEnumerable<ToolApprovalRequestContent> requests,
        Func<FunctionCallContent, CancellationToken, ValueTask<bool>> approve,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(approve);

        List<AIContent> responses = [];
        foreach (var request in requests)
        {
            var approved = false;
            if (request.ToolCall is FunctionCallContent call)
            {
                if (NeedsUser(call))
                {
                    approved = await approve(call, cancellationToken).ConfigureAwait(false);
                    AgentTelemetry.Decided(call.Name, approved);
                }
                else
                {
                    approved = true;
                }
            }

            responses.Add(request.CreateResponse(approved, approved ? null : "The user rejected this call."));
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
