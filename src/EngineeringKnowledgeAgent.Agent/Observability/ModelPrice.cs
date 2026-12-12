using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Observability;

/// <summary>
/// List price of a model in USD per million tokens, from configuration (<c>Agent:Pricing:{model}</c>).
/// A model without a price, such as a local one, adds nothing to the estimated cost.
/// </summary>
public sealed class ModelPrice
{
    public double Input { get; set; }

    public double Output { get; set; }

    public double Estimate(UsageDetails usage)
    {
        ArgumentNullException.ThrowIfNull(usage);

        return (((usage.InputTokenCount ?? 0) * Input) + ((usage.OutputTokenCount ?? 0) * Output)) / 1_000_000;
    }
}
