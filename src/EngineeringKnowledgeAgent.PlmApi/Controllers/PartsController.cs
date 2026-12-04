using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Domain;
using EngineeringKnowledgeAgent.PlmApi.OData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Controllers;

/// <summary>Read-only: parts are master data maintained by the PLM, not by the agent.</summary>
public sealed class PartsController(PlmDbContext db) : ODataController
{
    [EnableQuery(PageSize = PlmEdmModel.MaxPageSize)]
    public IQueryable<Part> Get() => db.Parts.AsNoTracking();

    [EnableQuery]
    public SingleResult<Part> Get([FromRoute] int key) =>
        SingleResult.Create(db.Parts.AsNoTracking().Where(p => p.Id == key));

    /// <summary>GET /odata/Parts({key})/WhereUsed(): all BOM lines above the part, level by level.</summary>
    [HttpGet]
    [EnableQuery(PageSize = PlmEdmModel.MaxPageSize)]
    public async Task<IActionResult> WhereUsed([FromRoute] int key, CancellationToken cancellationToken)
    {
        if (!await db.Parts.AnyAsync(p => p.Id == key, cancellationToken))
        {
            return NotFound();
        }

        return Ok(await WhereUsedQuery.RunAsync(db, key, cancellationToken));
    }
}
