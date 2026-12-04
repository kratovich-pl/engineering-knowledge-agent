using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Domain;
using EngineeringKnowledgeAgent.PlmApi.OData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Controllers;

/// <summary>Document metadata, so that <c>Parts?$expand=Documents</c> has an entity set to point to.</summary>
public sealed class DocumentsController(PlmDbContext db) : ODataController
{
    [EnableQuery(PageSize = PlmEdmModel.MaxPageSize)]
    public IQueryable<Document> Get() => db.Documents.AsNoTracking();

    [EnableQuery]
    public SingleResult<Document> Get([FromRoute] int key) =>
        SingleResult.Create(db.Documents.AsNoTracking().Where(d => d.Id == key));
}
