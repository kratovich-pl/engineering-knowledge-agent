using System.Data;
using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Domain;
using EngineeringKnowledgeAgent.PlmApi.OData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Controllers;

public sealed class ChangeRequestsController(PlmDbContext db, TimeProvider clock) : ODataController
{
    private const int MaxAffectedParts = 50;

    [EnableQuery(PageSize = PlmEdmModel.MaxPageSize)]
    public IQueryable<ChangeRequest> Get() => db.ChangeRequests.AsNoTracking();

    [EnableQuery]
    public SingleResult<ChangeRequest> Get([FromRoute] int key) =>
        SingleResult.Create(db.ChangeRequests.AsNoTracking().Where(cr => cr.Id == key));

    /// <summary>
    /// Creates a change request in status New. The client supplies Title, Description, Priority,
    /// RequestedBy and the affected parts, either as <c>"AffectedParts@odata.bind": ["Parts(12)"]</c>
    /// or as <c>"AffectedParts": [{ "Id": 12 }]</c>. Number, Status and dates are set by the server.
    /// The API itself does not ask for approval: the agent must get a human's confirmation before calling it.
    /// </summary>
    public async Task<IActionResult> Post([FromBody] ChangeRequest? changeRequest, CancellationToken cancellationToken)
    {
        if (changeRequest is null)
        {
            return BadRequest("The request body must be a ChangeRequest.");
        }

        var affectedPartIds = changeRequest.AffectedParts.Select(p => p.Id).Distinct().ToList();
        var error = Validate(changeRequest, affectedPartIds);
        if (error is not null)
        {
            return BadRequest(error);
        }

        var affectedParts = await db.Parts.Where(p => affectedPartIds.Contains(p.Id)).ToListAsync(cancellationToken);
        var missing = affectedPartIds.Except(affectedParts.Select(p => p.Id)).ToList();
        if (missing.Count > 0)
        {
            return BadRequest($"Unknown affected part id(s): {string.Join(", ", missing)}.");
        }

        var created = new ChangeRequest
        {
            Number = string.Empty, // assigned below, inside the transaction
            Title = changeRequest.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(changeRequest.Description) ? null : changeRequest.Description.Trim(),
            Priority = changeRequest.Priority,
            RequestedBy = changeRequest.RequestedBy.Trim(),
            Status = ChangeRequestStatus.New,
            CreatedAt = clock.GetUtcNow(),
        };
        foreach (var part in affectedParts)
        {
            created.AffectedParts.Add(part);
        }

        // Serializable: the range lock on the Number index keeps two concurrent posts from
        // reading the same last number. The unique index stays the final safety net.
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken))
        {
            created.Number = await NextNumberAsync(cancellationToken);
            db.ChangeRequests.Add(created);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return Created(created);
    }

    private static string? Validate(ChangeRequest changeRequest, List<int> affectedPartIds)
    {
        if (string.IsNullOrWhiteSpace(changeRequest.Title) || changeRequest.Title.Trim().Length > 200)
        {
            return "Title is required and must be at most 200 characters.";
        }

        if (string.IsNullOrWhiteSpace(changeRequest.RequestedBy) || changeRequest.RequestedBy.Trim().Length > 100)
        {
            return "RequestedBy is required and must be at most 100 characters.";
        }

        if (changeRequest.Description?.Trim().Length > 4000)
        {
            return "Description must be at most 4000 characters.";
        }

        if (!Enum.IsDefined(changeRequest.Priority))
        {
            return "Priority is not valid.";
        }

        if (affectedPartIds.Count is 0 or > MaxAffectedParts)
        {
            return $"A change request needs between 1 and {MaxAffectedParts} affected parts.";
        }

        return null;
    }

    private async Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        // Numbers are fixed-width ("CR-000123"), so the string maximum is the numeric maximum.
        var last = await db.ChangeRequests
            .Where(cr => cr.Number.StartsWith("CR-"))
            .MaxAsync(cr => (string?)cr.Number, cancellationToken);
        var next = last is null ? 1 : int.Parse(last.AsSpan(3), System.Globalization.CultureInfo.InvariantCulture) + 1;
        return $"CR-{next:D6}";
    }
}
