using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EngineeringKnowledgeAgent.Evals.Running;

/// <summary>
/// Answers the creation of a change request itself, so that an approved call of an eval does not change the PLM
/// data and every run starts from the same state. Everything else goes to the real API.
/// </summary>
public sealed class DryRunPlmHandler : DelegatingHandler
{
    public const string Number = "CR-999999";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Method == HttpMethod.Get)
        {
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        if (request.Method != HttpMethod.Post
            || request.RequestUri?.AbsolutePath.EndsWith("/ChangeRequests", StringComparison.Ordinal) != true
            || request.Content is null)
        {
            throw new InvalidOperationException($"Evals do not send {request.Method} {request.RequestUri} to the PLM system.");
        }

        var body = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false);
        return new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = JsonContent.Create(new
            {
                Number,
                Title = body.GetProperty("Title").GetString(),
                Status = "New",
                Priority = body.GetProperty("Priority").GetString(),
            }),
        };
    }
}
