using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.OData.Edm;
using Microsoft.OData.ModelBuilder;

namespace EngineeringKnowledgeAgent.PlmApi.OData;

/// <summary>The OData (EDM) model served under <see cref="RoutePrefix"/>.</summary>
public static class PlmEdmModel
{
    public const string RoutePrefix = "odata";

    public const string Namespace = "Plm";

    /// <summary>Upper bound for <c>$top</c> and the server page size: keeps responses small enough for an LLM tool.</summary>
    public const int MaxPageSize = 100;

    public static IEdmModel Build()
    {
        var builder = new ODataConventionModelBuilder { Namespace = Namespace, ContainerName = "PlmContainer" };

        // Capabilities annotations state what the API really supports, in $metadata and in the
        // generated OpenAPI document: parts, BOMs and documents are read-only; change requests
        // can be created, but not changed or deleted.
        var parts = ReadOnly(builder.EntitySet<Part>("Parts"));
        ReadOnly(builder.EntitySet<BomLine>("BomLines"));
        ReadOnly(builder.EntitySet<Document>("Documents"));
        var changeRequests = builder.EntitySet<ChangeRequest>("ChangeRequests");
        changeRequests.HasUpdateRestrictions().IsUpdatable(false);
        changeRequests.HasDeleteRestrictions().IsDeletable(false);

        // GET /odata/Parts({id})/WhereUsed(): every assembly that contains the part, on all levels.
        parts.EntityType
            .Function("WhereUsed")
            .ReturnsCollection<WhereUsedEntry>();

        return builder.GetEdmModel();
    }

    private static EntitySetConfiguration<T> ReadOnly<T>(EntitySetConfiguration<T> entitySet)
        where T : class
    {
        entitySet.HasInsertRestrictions().IsInsertable(false);
        entitySet.HasUpdateRestrictions().IsUpdatable(false);
        entitySet.HasDeleteRestrictions().IsDeletable(false);
        return entitySet;
    }
}
