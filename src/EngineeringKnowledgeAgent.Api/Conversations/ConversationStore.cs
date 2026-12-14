using System.Collections.Concurrent;
using EngineeringKnowledgeAgent.Agent.Tools;
using Microsoft.Agents.AI;

namespace EngineeringKnowledgeAgent.Api.Conversations;

/// <summary>One conversation with the agent. Only one run at a time may use it.</summary>
public sealed class Conversation(AgentSession session)
{
    private int _busy;

    public string Id { get; } = Guid.NewGuid().ToString("N");

    public AgentSession Session { get; } = session;

    /// <summary>
    /// The approval requests the last run ended with. They are kept here, so that a client only says yes or no
    /// and can never change what is executed.
    /// </summary>
    public ApprovalBatch Pending { get; set; } = ApprovalBatch.Empty;

    public long LastUsed { get; private set; } = Environment.TickCount64;

    public bool TryEnter()
    {
        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            return false;
        }

        LastUsed = Environment.TickCount64;
        return true;
    }

    public void Exit() => Volatile.Write(ref _busy, 0);
}

/// <summary>Conversations in memory: a restart forgets them, and the least recently used give way to new ones.</summary>
public sealed class ConversationStore
{
    public const int Capacity = 100;

    private readonly ConcurrentDictionary<string, Conversation> _conversations = new(StringComparer.Ordinal);

    public void Add(Conversation conversation)
    {
        ArgumentNullException.ThrowIfNull(conversation);

        foreach (var old in _conversations.Values.OrderBy(c => c.LastUsed).Take(_conversations.Count - Capacity + 1))
        {
            Remove(old.Id);
        }

        _conversations[conversation.Id] = conversation;
    }

    public Conversation? Find(string id) => _conversations.GetValueOrDefault(id);

    public bool Remove(string id) => _conversations.TryRemove(id, out _);
}
