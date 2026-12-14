using System.ComponentModel;

namespace EngineeringKnowledgeAgent.Agent.Tools;

/// <summary>Who raises change requests. Set by configuration, so the model cannot name another person.</summary>
public sealed record ChangeRequestAuthor(string Name);

/// <summary>One affected item of a new change request.</summary>
public sealed record AffectedPart(
    [property: Description("Part number, for example ASM-10002.")] string Number,
    [property: Description("Revision of the part as get_part returns it, for example B. Required.")] string Revision);
