using System.Net.Http.Json;
using System.Text.Json;

namespace EngineeringKnowledgeAgent.Agent.Plm;

/// <summary>Read access to the PLM OData API.</summary>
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

    private async Task<PlmPage<T>> GetAsync<T>(string url, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<PlmPage<T>>(new Uri(url, UriKind.Relative), Json, cancellationToken).ConfigureAwait(false)
        ?? throw new InvalidOperationException($"The PLM API returned no content for {url}.");
}
