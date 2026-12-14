using EngineeringKnowledgeAgent.Agent.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Api.Conversations;

/// <summary>
/// The chat API. The two POSTs that run the agent answer with server-sent events. There is no authentication:
/// whoever reaches the API can approve writes, so it is meant to listen on localhost only.
/// </summary>
public static class ConversationEndpoints
{
    public const int MaxMessageLength = 8000;

    public static void MapConversations(this IEndpointRouteBuilder routes)
    {
        var conversations = routes.MapGroup("/api/conversations");

        conversations.MapPost("/", async (AIAgent agent, ConversationStore store, CancellationToken cancellationToken) =>
        {
            var conversation = new Conversation(await agent.CreateSessionAsync(cancellationToken).ConfigureAwait(false));
            store.Add(conversation);
            return TypedResults.Ok(new ConversationCreated(conversation.Id));
        });

        conversations.MapDelete("/{id}", (string id, ConversationStore store) =>
            store.Remove(id) ? Results.NoContent() : Results.NotFound());

        conversations.MapPost("/{id}/messages", SendMessageAsync);
        conversations.MapPost("/{id}/approvals", AnswerApprovalsAsync);
    }

    private static async Task<IResult> SendMessageAsync(
        string id, MessageRequest request, ConversationStore store, ChatRunner runner, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > MaxMessageLength)
        {
            return Problem(StatusCodes.Status400BadRequest, $"The message needs 1 to {MaxMessageLength} characters.");
        }

        if (store.Find(id) is not { } conversation)
        {
            return Results.NotFound();
        }

        if (!conversation.TryEnter())
        {
            return Busy();
        }

        var pending = conversation.Pending;
        if (pending.ForUser.Any())
        {
            conversation.Exit();
            return Problem(StatusCodes.Status409Conflict, "Approve or reject the pending request first.");
        }

        // Refused calls the model has not heard about yet are answered together with the new message.
        var message = await ToolApproval.RespondAsync(
            pending, (_, _) => ValueTask.FromResult(false), cancellationToken).ConfigureAwait(false);
        message.Contents.Add(new TextContent(request.Message));
        conversation.Pending = ApprovalBatch.Empty;
        return TypedResults.ServerSentEvents(runner.RunAsync(
            conversation, message, pending, new HashSet<string>(), approvedWrite: false, cancellationToken));
    }

    private static async Task<IResult> AnswerApprovalsAsync(
        string id, ApprovalsRequest request, ConversationStore store, ChatRunner runner,
        CancellationToken cancellationToken)
    {
        if (store.Find(id) is not { } conversation)
        {
            return Results.NotFound();
        }

        if (!conversation.TryEnter())
        {
            return Busy();
        }

        var pending = conversation.Pending;
        var asked = pending.ForUser.ToList();
        var decisions = request.Decisions ?? [];
        var answered = asked
            .Select(r => (Request: r, Decisions: decisions.Where(d => d?.RequestId == r.RequestId).ToList()))
            .ToList();
        if (asked.Count == 0 || decisions.Count != asked.Count || answered.Any(a => a.Decisions.Count != 1))
        {
            conversation.Exit();
            return asked.Count == 0
                ? Problem(StatusCodes.Status409Conflict, "There is nothing to approve.")
                : Problem(StatusCodes.Status400BadRequest, "Give exactly one decision for every pending request.");
        }

        var approvals = answered.ToDictionary(
            a => (FunctionCallContent)a.Request.ToolCall,
            a => a.Decisions[0].Approved,
            (IEqualityComparer<FunctionCallContent>)ReferenceEqualityComparer.Instance);
        var message = await ToolApproval.RespondAsync(
            pending, (call, _) => ValueTask.FromResult(approvals[call]), cancellationToken).ConfigureAwait(false);

        // Used up now: the same decision cannot be sent twice.
        conversation.Pending = ApprovalBatch.Empty;
        var rejected = approvals.Where(a => !a.Value).Select(a => a.Key.CallId).ToHashSet(StringComparer.Ordinal);
        return TypedResults.ServerSentEvents(runner.RunAsync(
            conversation, message, pending, rejected, approvals.Values.Any(approved => approved), cancellationToken));
    }

    private static IResult Busy() => Problem(StatusCodes.Status409Conflict, "The conversation is still answering.");

    private static IResult Problem(int status, string detail) => Results.Problem(detail, statusCode: status);
}
