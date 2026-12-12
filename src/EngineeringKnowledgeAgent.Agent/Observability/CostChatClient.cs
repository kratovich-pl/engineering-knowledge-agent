using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Observability;

/// <summary>Adds the estimated cost of every model call to the <c>agent.cost</c> metric.</summary>
internal sealed class CostChatClient(IChatClient inner, string model, ModelPrice price) : DelegatingChatClient(inner)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
        if (response.Usage is { } usage)
        {
            AgentTelemetry.Spent(model, price.Estimate(usage));
        }

        return response;
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Providers report usage in pieces or once at the end; the sum is right in both cases.
        var usage = new UsageDetails();
        try
        {
            await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken)
                .ConfigureAwait(false))
            {
                foreach (var content in update.Contents.OfType<UsageContent>())
                {
                    usage.Add(content.Details);
                }

                yield return update;
            }
        }
        finally
        {
            // Also after a stream that was cut off: what was reported is paid for.
            AgentTelemetry.Spent(model, price.Estimate(usage));
        }
    }
}
