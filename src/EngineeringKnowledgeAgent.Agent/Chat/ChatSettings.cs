namespace EngineeringKnowledgeAgent.Agent.Chat;

/// <summary>
/// Configuration section <c>Agent:Chat</c>: which model answers. Switching between a local model and
/// Claude changes only these values.
/// </summary>
public sealed class ChatSettings
{
    public const string SectionName = "Agent:Chat";

    public const string Ollama = "Ollama";

    public const string Anthropic = "Anthropic";

    public string Provider { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    /// <summary>Output token limit of one model call.</summary>
    public int MaxOutputTokens { get; set; } = 4096;

    /// <summary>Anthropic only; keep it in user secrets. Empty: the SDK uses its own credentials (ANTHROPIC_API_KEY).</summary>
    public string? ApiKey { get; set; }

    /// <summary>Ollama only.</summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>Ollama only: context window in tokens. Too small a window silently drops the oldest messages.</summary>
    public int ContextLength { get; set; } = 16384;

    /// <summary>Ollama only; current Claude models do not accept sampling parameters.</summary>
    public float? Temperature { get; set; }

    /// <summary>Ollama only: let a reasoning model think before answering (slower).</summary>
    public bool Think { get; set; }
}
