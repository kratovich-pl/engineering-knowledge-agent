namespace EngineeringKnowledgeAgent.Agent.Plm;

/// <summary>The PLM API refused a write as invalid, so nothing was changed.</summary>
public sealed class PlmRejectedException : Exception
{
    public PlmRejectedException()
    {
    }

    public PlmRejectedException(string message)
        : base(message)
    {
    }

    public PlmRejectedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
