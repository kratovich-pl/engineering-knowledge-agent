using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Domain;
using EngineeringKnowledgeAgent.PlmApi.OData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Controllers;

public sealed class BomLinesController(PlmDbContext db) : ODataController
{
    [EnableQuery(PageSize = PlmEdmModel.MaxPageSize)]
    public IQueryable<BomLine> Get() => db.BomLines.AsNoTracking();

    [EnableQuery]
    public SingleResult<BomLine> Get([FromRoute] int key) =>
        SingleResult.Create(db.BomLines.AsNoTracking().Where(l => l.Id == key));
}
