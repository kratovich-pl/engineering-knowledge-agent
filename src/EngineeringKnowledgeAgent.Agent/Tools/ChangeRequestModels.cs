namespace EngineeringKnowledgeAgent.Agent.Tools;

/// <summary>Who raises change requests. Set by configuration, so the model cannot name another person.</summary>
public sealed record ChangeRequestAuthor(string Name);

/// <summary>One affected item of a new change request.</summary>
public sealed record AffectedPart(string Number, string Revision);
