namespace EngineeringKnowledgeAgent.PlmApi.Domain;

/// <summary>Lifecycle state shared by parts and documents.</summary>
public enum LifecycleState
{
    InWork,
    InReview,
    Released,
    Obsolete,
}

/// <summary>How a part is sourced: assemblies have BOMs, the others are leaves.</summary>
public enum PartType
{
    Assembly,
    Manufactured,
    Purchased,
}

public enum DocumentType
{
    Specification,
    Drawing,
    Datasheet,
    Manual,
    Procedure,
    TestReport,
}

public enum ChangeRequestStatus
{
    New,
    InReview,
    Approved,
    Rejected,
    Implemented,
}

public enum ChangeRequestPriority
{
    Low,
    Medium,
    High,
    Critical,
}
