namespace EngineeringKnowledgeAgent.Api.Conversations;

public sealed record MessageRequest(string? Message);

/// <summary>A decision without <c>approved: true</c> is a rejection.</summary>
public sealed record ApprovalDecision(string? RequestId, bool Approved);

public sealed record ApprovalsRequest(IReadOnlyList<ApprovalDecision>? Decisions);

public sealed record ConversationCreated(string ConversationId);

/// <summary>Data of the <c>text</c> event: the next piece of the answer.</summary>
public sealed record TextEvent(string Text);

/// <summary>Data of the <c>tool_call</c> event: the agent is running a tool.</summary>
public sealed record ToolCallEvent(string CallId, string Name, IDictionary<string, object?>? Arguments);

/// <summary>Data of the <c>tool_result</c> event; <c>Status</c> is ok, error or rejected.</summary>
public sealed record ToolResultEvent(string CallId, string? Name, string Status, string? Error);

/// <summary>
/// Data of the <c>citation</c> event: a source a tool returned, as the answer cites it in square brackets.
/// <c>Text</c> is the passage, for document search.
/// </summary>
public sealed record CitationEvent(string CallId, string Source, string? Text);

/// <summary>Data of the <c>approval_request</c> event: a write that waits for the user's decision.</summary>
public sealed record ApprovalRequestEvent(
    string RequestId, string CallId, string Name, IDictionary<string, object?>? Arguments, string RequestedBy);

public sealed record ErrorEvent(string Message);

/// <summary>Data of the last event, <c>done</c>; <c>Status</c> is completed, awaiting_approval or failed.</summary>
public sealed record DoneEvent(string Status);
