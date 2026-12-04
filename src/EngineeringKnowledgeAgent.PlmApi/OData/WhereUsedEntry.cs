using EngineeringKnowledgeAgent.PlmApi.Domain;

namespace EngineeringKnowledgeAgent.PlmApi.OData;

/// <summary>
/// One BOM line on the way up from a part to its top-level products. <see cref="Level"/> 1 lines
/// contain the part itself; level 2 lines contain those parents, and so on. Together the entries
/// form the where-used tree: follow <see cref="ChildPartId"/> to <see cref="ParentPartId"/>.
/// </summary>
public sealed class WhereUsedEntry
{
    public int Level { get; init; }

    public int BomLineId { get; init; }

    public int ChildPartId { get; init; }

    public int ParentPartId { get; init; }

    public required string ParentNumber { get; init; }

    public required string ParentRevision { get; init; }

    public required string ParentName { get; init; }

    public LifecycleState ParentState { get; init; }

    public int FindNumber { get; init; }

    public decimal Quantity { get; init; }
}
