using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Api.Conversations;

/// <summary>Runs the agent once and turns what happens into the events of the stream.</summary>
public sealed partial class ChatRunner(
    AIAgent agent, AgentTools tools, ChangeRequestAuthor author, ConversationStore store, ILogger<ChatRunner> logger)
{
    /// <summary>
    /// The caller has entered the conversation; this leaves it. <paramref name="answered"/> holds the requests
    /// <paramref name="message"/> answers, <paramref name="rejected"/> the ids of the calls the user has just
    /// rejected, and <paramref name="approvedWrite"/> says a write was just approved.
    /// </summary>
    public async IAsyncEnumerable<SseItem<object>> RunAsync(
        Conversation conversation,
        ChatMessage message,
        ApprovalBatch answered,
        IReadOnlySet<string> rejected,
        bool approvedWrite,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        ArgumentNullException.ThrowIfNull(answered);
        ArgumentNullException.ThrowIfNull(rejected);

        var batch = ApprovalBatch.Empty;

        // Requests nobody has been asked about stay open if the run that answers them does not finish.
        var unanswered = answered.ForUser.Any() ? ApprovalBatch.Empty : answered;

        // Calls refused without asking are not shown: the user never saw them and nothing ran.
        HashSet<string> refused = new(answered.Problems.Keys, StringComparer.Ordinal);
        Dictionary<string, string> names = new(StringComparer.Ordinal);
        var completed = false;
        var failed = false;
        var gaveUp = false;
        try
        {
            // One run of the agent, plus one more each time all it asks for is bound to fail.
            for (var round = 0; ; round++)
            {
                List<ToolApprovalRequestContent> requests = [];
                var updates = agent.RunStreamingAsync(message, conversation.Session, cancellationToken: cancellationToken)
                    .GetAsyncEnumerator(cancellationToken);
                await using (updates.ConfigureAwait(false))
                {
                    while (!failed)
                    {
                        try
                        {
                            if (!await updates.MoveNextAsync().ConfigureAwait(false))
                            {
                                break;
                            }
                        }
                        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
                        {
                            RunFailed(logger, e, conversation.Id);
                            failed = true;
                            continue;
                        }

                        foreach (var content in updates.Current.Contents)
                        {
                            if (content is ToolApprovalRequestContent request)
                            {
                                requests.Add(request);
                                continue;
                            }

                            foreach (var item in Events(content, names, rejected, refused))
                            {
                                yield return item;
                            }
                        }
                    }
                }

                if (failed)
                {
                    break;
                }

                batch = await ToolApproval.ReviewAsync(requests, tools.FindProblemAsync, cancellationToken)
                    .ConfigureAwait(false);
                refused.UnionWith(batch.Problems.Keys);
                gaveUp = batch.Problems.Count > 0 && !batch.ForUser.Any() && round == ToolApproval.MaxRefusedRounds;
                if (batch.Problems.Count == 0 || batch.ForUser.Any() || gaveUp)
                {
                    completed = true;
                    break;
                }

                unanswered = batch;
                message = await ToolApproval.RespondAsync(
                    batch, (_, _) => ValueTask.FromResult(false), cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            // The history of a run that stopped half way does not show whether an approved write happened.
            // Dropping the conversation makes sure that approval can never be used a second time.
            if (!completed && approvedWrite)
            {
                store.Remove(conversation.Id);
            }

            // Set before leaving, so that no other request can slip in between.
            conversation.Pending = completed ? batch : unanswered;

            // Left before the last events: a client may answer as soon as it reads them.
            conversation.Exit();
        }

        if (failed || gaveUp)
        {
            yield return Item("error", new ErrorEvent(
                gaveUp ? "The assistant could not prepare a valid change request. Name the part and its revision."
                : approvedWrite ? "The run failed after the approval. Check the PLM system before raising the request "
                    + "again, and start a new conversation."
                : "The assistant could not answer. A service it needs may be unavailable."));
            yield return Item("done", new DoneEvent("failed"));
            yield break;
        }

        var waiting = false;
        foreach (var request in batch.ForUser)
        {
            var call = (FunctionCallContent)request.ToolCall;
            waiting = true;
            yield return Item("approval_request",
                new ApprovalRequestEvent(request.RequestId, call.CallId, call.Name, call.Arguments, author.Name));
        }

        yield return Item("done", new DoneEvent(waiting ? "awaiting_approval" : "completed"));
    }

    private static IEnumerable<SseItem<object>> Events(
        AIContent content, Dictionary<string, string> names, IReadOnlySet<string> rejected,
        HashSet<string> refused)
    {
        switch (content)
        {
            case TextContent { Text.Length: > 0 } text:
                yield return Item("text", new TextEvent(text.Text));
                break;

            // The framework repeats a rejected call; it does not run, so it is not announced.
            case FunctionCallContent call:
                names[call.CallId] = call.Name;
                if (!rejected.Contains(call.CallId) && !refused.Contains(call.CallId))
                {
                    yield return Item("tool_call", new ToolCallEvent(call.CallId, call.Name, call.Arguments));
                }

                break;

            case FunctionResultContent result:
                if (refused.Contains(result.CallId))
                {
                    break;
                }

                var name = names.GetValueOrDefault(result.CallId);
                if (rejected.Contains(result.CallId))
                {
                    yield return Item("tool_result", new ToolResultEvent(result.CallId, name, "rejected", null));
                    break;
                }

                var json = result.Result is JsonElement { ValueKind: JsonValueKind.Object } element ? element : default;
                var error = result.Exception is null ? Property(json, "error") : "The tool failed.";
                yield return Item("tool_result",
                    new ToolResultEvent(result.CallId, name, error is null ? "ok" : "error", error));
                foreach (var citation in Citations(result.CallId, json))
                {
                    yield return Item("citation", citation);
                }

                break;
        }
    }

    // Tools name their source in "source": one for the result, or one for every passage of a search.
    private static IEnumerable<CitationEvent> Citations(string callId, JsonElement result)
    {
        if (result.ValueKind != JsonValueKind.Object)
        {
            yield break;
        }

        if (Property(result, "source") is { } source)
        {
            yield return new CitationEvent(callId, source, null);
        }

        if (result.TryGetProperty("passages", out var passages))
        {
            foreach (var passage in passages.EnumerateArray())
            {
                if (Property(passage, "source") is { } passageSource)
                {
                    yield return new CitationEvent(callId, passageSource, Property(passage, "text"));
                }
            }
        }
    }

    private static string? Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
            ? value.GetString()
            : null;

    private static SseItem<object> Item(string type, object data) => new(data, type);

    [LoggerMessage(Level = LogLevel.Error, Message = "The agent run of conversation {ConversationId} failed.")]
    private static partial void RunFailed(ILogger logger, Exception exception, string conversationId);
}
