using System.ComponentModel;
using System.Text.Json;
using System.Text.RegularExpressions;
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
public sealed partial class AgentTools(IServiceScopeFactory scopes, ChangeRequestAuthor author)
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
        [Description("Optional PLM part number: ASM-, MFG- or PUR- followed by 5 digits, for example PUR-30088. "
            + "Searches only documents about that part. A product or model name is not a part number: put it in "
            + "the query and omit this. Also omit it for general engineering questions.")] string? partNumber = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Error("The query is empty.");
        }

        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var search = scope.ServiceProvider.GetRequiredService<DocumentSearch>();

            // A filter that matches nothing would read as "not found", so a bad one is dropped and the model is told.
            string? note = null;
            var part = string.IsNullOrWhiteSpace(partNumber) ? null : partNumber.Trim().ToUpperInvariant();
            if (part is not null && !PartNumber().IsMatch(part))
            {
                note = $"'{partNumber}' is not a part number, so the partNumber filter was ignored and all documents were searched.";
                part = null;
            }

            var filter = new SearchFilter { PartNumbers = part is null ? [] : [part] };
            var results = await search.SearchAsync(query, filter, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (results.Count == 0 && part is not null)
            {
                note = $"No document lists part {part}. These passages are from all documents and may be about other parts.";
                results = await search.SearchAsync(query, cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            var passages = results.Select(r => new { source = Source(r.Citation), text = r.Content }).ToList();
            return note is null ? new { passages } : new { note, passages };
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
        [Description("Every affected part with its revision. Look the revisions up with get_part before this call; "
            + "do not guess them and never leave one empty.")]
        AffectedPart[] affectedParts,
        CancellationToken cancellationToken = default)
    {
        if (FindArgumentProblem(title, description, priority, affectedParts) is { } problem)
        {
            return Error(problem);
        }

        var level = Level(priority)!;
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var plm = scope.ServiceProvider.GetRequiredService<PlmClient>();

            IReadOnlyList<int> ids;
            try
            {
                (ids, var unknown) = await FindPartsAsync(plm, affectedParts, cancellationToken).ConfigureAwait(false);
                if (unknown is not null)
                {
                    return Error($"{unknown} Nothing was created.");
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

    /// <summary>
    /// Why the call is bound to fail, or null if a person can be asked to approve it. Only reads. The arguments
    /// are bound the same way as for the tool itself and are left unchanged.
    /// </summary>
    public async Task<string?> FindProblemAsync(FunctionCallContent call, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (call.Name != CreateChangeRequest)
        {
            return null;
        }

        var check = AIFunctionFactory.Create(CheckChangeRequestAsync, "check_change_request");
        try
        {
            var arguments = new AIFunctionArguments(call.Arguments?.ToDictionary(a => a.Key, a => a.Value));
            var result = await check.InvokeAsync(arguments, cancellationToken).ConfigureAwait(false);
            return result is JsonElement { ValueKind: JsonValueKind.String } problem ? problem.GetString() : null;
        }
        catch (Exception e) when (e is ArgumentException or JsonException)
        {
            return $"The arguments do not match the schema of the tool: {e.Message}";
        }
    }

    // Has the parameters of CreateChangeRequestAsync.
    private async Task<string?> CheckChangeRequestAsync(
        string title,
        string description,
        string priority,
        AffectedPart[] affectedParts,
        CancellationToken cancellationToken = default)
    {
        if (FindArgumentProblem(title, description, priority, affectedParts) is { } problem)
        {
            return problem;
        }

        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var plm = scope.ServiceProvider.GetRequiredService<PlmClient>();
            try
            {
                return (await FindPartsAsync(plm, affectedParts, cancellationToken).ConfigureAwait(false)).Problem;
            }
            catch (Exception e) when (e is HttpRequestException or JsonException)
            {
                // Nothing is known to be wrong with the arguments; the tool reports the outage if approved.
                return null;
            }
        }
    }

    // The limits are those of the PLM API.
    private static string? FindArgumentProblem(
        string? title, string? description, string? priority, AffectedPart[]? affectedParts)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "The title is empty.";
        }

        if (title.Trim().Length > 200)
        {
            return "The title is longer than 200 characters.";
        }

        if (description?.Trim().Length > 4000)
        {
            return "The description is longer than 4000 characters.";
        }

        if (Level(priority) is null)
        {
            return $"The priority must be one of: {string.Join(", ", Priorities)}.";
        }

        if (affectedParts is null || affectedParts.Length == 0
            || affectedParts.Any(p => string.IsNullOrWhiteSpace(p?.Number) || string.IsNullOrWhiteSpace(p.Revision)))
        {
            return "Give at least one affected part, each with its number and revision. "
                + "Look the revisions up with get_part.";
        }

        return affectedParts.Length > 50 ? "A change request takes at most 50 affected parts." : null;
    }

    private static string? Level(string? priority) =>
        Priorities.FirstOrDefault(p => string.Equals(p, priority?.Trim(), StringComparison.OrdinalIgnoreCase));

    // The human approves exactly these revisions, so none of them is replaced by a default.
    private static async Task<(IReadOnlyList<int> Ids, string? Problem)> FindPartsAsync(
        PlmClient plm, AffectedPart[] affectedParts, CancellationToken cancellationToken)
    {
        var ids = new List<int>();
        foreach (var affected in affectedParts)
        {
            var revisions = await plm.GetRevisionsAsync(affected.Number, cancellationToken).ConfigureAwait(false);
            var part = revisions.FirstOrDefault(
                p => string.Equals(p.Revision, affected.Revision.Trim(), StringComparison.OrdinalIgnoreCase));
            if (part is null)
            {
                return (ids, $"There is no part '{affected.Number}' rev '{affected.Revision}'.");
            }

            ids.Add(part.Id);
        }

        return (ids, null);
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

    [GeneratedRegex("^(ASM|MFG|PUR)-[0-9]{5}$")]
    private static partial Regex PartNumber();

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
