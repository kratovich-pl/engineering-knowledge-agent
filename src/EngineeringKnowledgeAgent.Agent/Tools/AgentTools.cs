using System.ComponentModel;
using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Plm;
using EngineeringKnowledgeAgent.Rag.Search;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace EngineeringKnowledgeAgent.Agent.Tools;

/// <summary>
/// The tools of the agent. All of them only read, except <c>create_change_request</c>, which runs only after
/// a human has approved the call (see <see cref="ToolApproval"/>). Failures are returned as <c>error</c> results
/// rather than thrown, so the model can correct its arguments or tell the user what is unavailable.
/// </summary>
public sealed class AgentTools(IServiceScopeFactory scopes, ChangeRequestAuthor author)
{
    public const string SearchDocs = "search_docs";
    public const string GetPart = "get_part";
    public const string GetBom = "get_bom";
    public const string WhereUsed = "where_used";
    public const string CreateChangeRequest = "create_change_request";

    private static readonly string[] Priorities = ["Low", "Medium", "High", "Critical"];

    public IList<AITool> Create() =>
    [
        AIFunctionFactory.Create(SearchDocsAsync, SearchDocs),
        AIFunctionFactory.Create(GetPartAsync, GetPart),
        AIFunctionFactory.Create(GetBomAsync, GetBom),
        AIFunctionFactory.Create(WhereUsedAsync, WhereUsed),
        new ApprovalRequiredAIFunction(AIFunctionFactory.Create(CreateChangeRequestAsync, CreateChangeRequest)),
    ];

    [Description("Searches technical documentation: product manuals, datasheets, procedures, specifications, reports "
        + "and general engineering handbooks (how pumps, valves, motors and instruments work). "
        + "Returns text passages, each with the source to cite.")]
    private async Task<object> SearchDocsAsync(
        [Description("What to look for, as a full question or phrase in English.")] string query,
        [Description("Optional part number, for example PUR-30088, to search only documents about that part. "
            + "Omit it for general engineering questions.")] string? partNumber = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Error("The query is empty.");
        }

        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var filter = new SearchFilter { PartNumbers = string.IsNullOrWhiteSpace(partNumber) ? [] : [partNumber.Trim()] };
            var results = await scope.ServiceProvider.GetRequiredService<DocumentSearch>()
                .SearchAsync(query, filter, cancellationToken: cancellationToken).ConfigureAwait(false);
            return new { passages = results.Select(r => new { source = Source(r.Citation), text = r.Content }).ToList() };
        }
    }

    [Description("Gets a part from the PLM system by its number: every revision with name, type, lifecycle state, "
        + "material and the change requests that affect it.")]
    private Task<object> GetPartAsync(
        [Description("Part number, for example ASM-10002.")] string number,
        CancellationToken cancellationToken = default) =>
        WithPlmAsync(number, revision: null, (_, revisions, _) => Task.FromResult<object>(new
        {
            source = $"PLM part {revisions[0].Number}",
            revisions = revisions.Select(p => new
            {
                p.Number,
                p.Revision,
                p.Name,
                p.Description,
                p.Type,
                p.State,
                p.UnitOfMeasure,
                p.Material,
                p.ChangeRequests,
            }).ToList(),
        }), cancellationToken);

    [Description("Gets the bill of materials of an assembly from the PLM system: its direct components with quantities. "
        + "Call it again for a sub-assembly to go one level deeper.")]
    private Task<object> GetBomAsync(
        [Description("Part number of the assembly, for example ASM-10002.")] string number,
        [Description("Optional revision. Default: the latest released one.")] string? revision = null,
        CancellationToken cancellationToken = default) =>
        WithPlmAsync(number, revision, async (plm, _, part) =>
        {
            var bom = await plm.GetBomAsync(part.Id, cancellationToken).ConfigureAwait(false);
            return new
            {
                source = $"PLM BOM of {part.Number} rev {part.Revision}",
                assembly = new { part.Number, part.Revision, part.Name, part.State },
                components = bom.Value.Select(l => new
                {
                    l.FindNumber,
                    Quantity = Number(l.Quantity),
                    l.Child.UnitOfMeasure,
                    l.Child.Number,
                    l.Child.Revision,
                    l.Child.Name,
                    l.Child.State,
                }).ToList(),
                truncated = bom.NextLink is not null,
            };
        }, cancellationToken);

    [Description("Finds where a part is used, from the PLM system: every assembly that contains it, directly "
        + "(level 1) or through sub-assemblies (level 2 and higher).")]
    private Task<object> WhereUsedAsync(
        [Description("Part number, for example PUR-30088.")] string number,
        [Description("Optional revision. Default: the latest released one.")] string? revision = null,
        CancellationToken cancellationToken = default) =>
        WithPlmAsync(number, revision, async (plm, revisions, part) =>
        {
            var usage = await plm.GetWhereUsedAsync(part.Id, cancellationToken).ConfigureAwait(false);
            var numbers = usage.Value.DistinctBy(u => u.ParentPartId).ToDictionary(u => u.ParentPartId, u => u.ParentNumber);
            numbers[part.Id] = part.Number;
            return new
            {
                source = $"PLM where-used of {part.Number} rev {part.Revision}",
                usedIn = usage.Value.Select(u => new
                {
                    u.Level,
                    contains = numbers.GetValueOrDefault(u.ChildPartId),
                    assembly = u.ParentNumber,
                    revision = u.ParentRevision,
                    name = u.ParentName,
                    state = u.ParentState,
                    quantity = Number(u.Quantity),
                }).ToList(),
                truncated = usage.NextLink is not null,
            };
        }, cancellationToken);

    [Description("Creates a change request in the PLM system, in status New. The user is asked to approve the call "
        + "before it runs. Use it only when the user asks to create or raise a change request.")]
    private async Task<object> CreateChangeRequestAsync(
        [Description("Short title of the change, at most 200 characters.")] string title,
        [Description("What should change and why.")] string description,
        [Description("Low, Medium, High or Critical.")] string priority,
        [Description("Every affected part with its revision. Look the revisions up with get_part; do not guess them.")]
        AffectedPart[] affectedParts,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Error("The title is empty.");
        }

        var level = Priorities.FirstOrDefault(p => string.Equals(p, priority?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (level is null)
        {
            return Error($"The priority must be one of: {string.Join(", ", Priorities)}.");
        }

        if (affectedParts is null || affectedParts.Length == 0
            || affectedParts.Any(p => string.IsNullOrWhiteSpace(p?.Number) || string.IsNullOrWhiteSpace(p.Revision)))
        {
            return Error("Give at least one affected part, each with its number and revision.");
        }

        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var plm = scope.ServiceProvider.GetRequiredService<PlmClient>();

            // The human approved exactly these revisions, so none of them is replaced by a default.
            var ids = new List<int>();
            try
            {
                foreach (var affected in affectedParts)
                {
                    var revisions = await plm.GetRevisionsAsync(affected.Number, cancellationToken).ConfigureAwait(false);
                    var part = revisions.FirstOrDefault(
                        p => string.Equals(p.Revision, affected.Revision.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (part is null)
                    {
                        return Error($"There is no part '{affected.Number}' rev '{affected.Revision}'. Nothing was created.");
                    }

                    ids.Add(part.Id);
                }
            }
            catch (Exception e) when (e is HttpRequestException or JsonException)
            {
                return Error("The PLM system is not available. Nothing was created.");
            }

            try
            {
                var created = await plm.CreateChangeRequestAsync(
                    new NewChangeRequest(title.Trim(), description?.Trim(), level, author.Name, ids), cancellationToken)
                    .ConfigureAwait(false);
                return new
                {
                    source = $"PLM change request {created.Number}",
                    created.Number,
                    created.Title,
                    created.Status,
                    created.Priority,
                };
            }
            catch (PlmRejectedException e)
            {
                return Error($"The PLM system refused the change request: {e.Message} Nothing was created.");
            }
            catch (Exception e) when (e is HttpRequestException or JsonException)
            {
                // The request may have reached the server: a blind retry could create a duplicate.
                return Error("The PLM system did not confirm the change request. It may or may not exist; do not retry.");
            }
        }
    }

    // Looks up the revisions of the part and picks one: the requested, else the latest released, else the newest.
    private async Task<object> WithPlmAsync(
        string number,
        string? revision,
        Func<PlmClient, IReadOnlyList<PlmPart>, PlmPart, Task<object>> run,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            return Error("The part number is empty.");
        }

        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var plm = scope.ServiceProvider.GetRequiredService<PlmClient>();
            try
            {
                var revisions = await plm.GetRevisionsAsync(number, cancellationToken).ConfigureAwait(false);
                if (revisions.Count == 0)
                {
                    return Error($"There is no part with the number '{number}'.");
                }

                var part = string.IsNullOrWhiteSpace(revision)
                    ? revisions.FirstOrDefault(p => p.State == "Released") ?? revisions[0]
                    : revisions.FirstOrDefault(p => string.Equals(p.Revision, revision.Trim(), StringComparison.OrdinalIgnoreCase));
                return part is null
                    ? Error($"Part {number} has no revision '{revision}'. Revisions: {string.Join(", ", revisions.Select(p => p.Revision))}.")
                    : await run(plm, revisions, part).ConfigureAwait(false);
            }
            catch (Exception e) when (e is HttpRequestException or JsonException)
            {
                return Error("The PLM system is not available.");
            }
        }
    }

    private static object Error(string message) => new { error = message };

    // The database returns quantities with four decimals; a model repeats "1.0000" literally.
    private static double Number(decimal value) => (double)value;

    private static string Source(Citation citation)
    {
        var document = citation.DocumentNumber is null
            ? citation.SourcePath
            : $"{citation.DocumentNumber} rev {citation.Revision}";
        var section = citation.Section is null ? string.Empty : $", {citation.Section}";
        var page = citation.PageStart is null ? string.Empty
            : citation.PageStart == citation.PageEnd ? $", page {citation.PageStart}"
            : $", pages {citation.PageStart}-{citation.PageEnd}";
        return document + section + page;
    }
}
