using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EngineeringKnowledgeAgent.Agent.Plm;

/// <summary>
/// Access to the PLM OData API. <see cref="CreateChangeRequestAsync"/> is the only write and does not ask for
/// approval itself: the agent calls it only from a tool that requires it.
/// </summary>
public sealed class PlmClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>All revisions of a part, newest first, with the change requests that affect each.</summary>
    public async Task<IReadOnlyList<PlmPart>> GetRevisionsAsync(string number, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);

        // The number comes from a model: a quote is doubled so it cannot end the OData string literal.
        var filter = Uri.EscapeDataString($"Number eq '{number.Trim().Replace("'", "''", StringComparison.Ordinal)}'");
        var page = await GetAsync<PlmPart>(
            $"odata/Parts?$filter={filter}&$orderby=Revision desc"
            + "&$expand=ChangeRequests($select=Number,Title,Status,Priority)",
            cancellationToken).ConfigureAwait(false);
        return page.Value;
    }

    public Task<PlmPage<PlmBomLine>> GetBomAsync(int partId, CancellationToken cancellationToken = default) =>
        GetAsync<PlmBomLine>(
            $"odata/BomLines?$filter=ParentPartId eq {partId}&$orderby=FindNumber"
            + "&$expand=Child($select=Number,Revision,Name,State,UnitOfMeasure)",
            cancellationToken);

    public Task<PlmPage<PlmWhereUsed>> GetWhereUsedAsync(int partId, CancellationToken cancellationToken = default) =>
        GetAsync<PlmWhereUsed>($"odata/Parts({partId})/WhereUsed()", cancellationToken);

    public async Task<PlmChangeRequest> CreateChangeRequestAsync(
        NewChangeRequest changeRequest, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(changeRequest);

        var body = new Dictionary<string, object?>
        {
            ["Title"] = changeRequest.Title,
            ["Description"] = changeRequest.Description,
            ["Priority"] = changeRequest.Priority,
            ["RequestedBy"] = changeRequest.RequestedBy,
            ["AffectedParts@odata.bind"] = changeRequest.AffectedPartIds.Select(id => $"Parts({id})").ToList(),
        };
        using var response = await http.PostAsJsonAsync(
            new Uri("odata/ChangeRequests", UriKind.Relative), body, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new PlmRejectedException(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PlmChangeRequest>(Json, cancellationToken).ConfigureAwait(false)
            ?? throw new JsonException("The PLM API returned no change request.");
    }

    private async Task<PlmPage<T>> GetAsync<T>(string url, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<PlmPage<T>>(new Uri(url, UriKind.Relative), Json, cancellationToken).ConfigureAwait(false)
        ?? throw new InvalidOperationException($"The PLM API returned no content for {url}.");
}
