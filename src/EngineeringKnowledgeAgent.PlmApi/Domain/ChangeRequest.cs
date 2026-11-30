namespace EngineeringKnowledgeAgent.PlmApi.Domain;

/// <summary>A request to change one or more parts (the affected items).</summary>
public class ChangeRequest
{
    public int Id { get; set; }

    /// <summary>Human-readable number, e.g. "CR-000123".</summary>
    public required string Number { get; set; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public ChangeRequestStatus Status { get; set; }

    public ChangeRequestPriority Priority { get; set; }

    public required string RequestedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }

    public ICollection<Part> AffectedParts { get; } = [];
}
