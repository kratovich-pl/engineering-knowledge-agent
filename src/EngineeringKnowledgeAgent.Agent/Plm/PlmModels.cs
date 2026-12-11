namespace EngineeringKnowledgeAgent.Agent.Plm;

public sealed record PlmPart(
    int Id,
    string Number,
    string Revision,
    string Name,
    string? Description,
    string Type,
    string State,
    string UnitOfMeasure,
    string? Material,
    IReadOnlyList<PlmChangeRequest>? ChangeRequests = null);

public sealed record PlmChangeRequest(string Number, string Title, string Status, string Priority);

public sealed record PlmBomLine(int FindNumber, decimal Quantity, PlmBomChild Child);

public sealed record PlmBomChild(string Number, string Revision, string Name, string State, string UnitOfMeasure);

public sealed record PlmWhereUsed(
    int Level,
    int ChildPartId,
    int ParentPartId,
    string ParentNumber,
    string ParentRevision,
    string ParentName,
    string ParentState,
    decimal Quantity);

/// <summary>One page of an OData collection; <c>NextLink</c> is set when the server truncated the result.</summary>
public sealed record PlmPage<T>(IReadOnlyList<T> Value)
{
    [System.Text.Json.Serialization.JsonPropertyName("@odata.nextLink")]
    public string? NextLink { get; init; }
}
