using Microsoft.OData.Edm;
using Microsoft.OpenApi;
using Microsoft.OpenApi.OData;

namespace EngineeringKnowledgeAgent.PlmApi.OData;

/// <summary>
/// Serves an OpenAPI document generated from the EDM model. ASP.NET Core's own generator
/// (ApiExplorer) does not see OData's convention-routed controllers, so its document would be empty.
/// </summary>
public static class ODataOpenApi
{
    public const string Path = "/openapi/v1.json";

    public static IEndpointConventionBuilder MapODataOpenApi(this IEndpointRouteBuilder endpoints, IEdmModel model)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet(Path, async (HttpContext context) =>
        {
            var serviceRoot = new Uri($"{context.Request.Scheme}://{context.Request.Host}{context.Request.PathBase}/{PlmEdmModel.RoutePrefix}");
            var document = model.ConvertToOpenApi(new OpenApiConvertSettings
            {
                ServiceRoot = serviceRoot,
                SemVerVersion = "1.0.0",
                EnableKeyAsSegment = false, // this API uses Parts(12), not Parts/12
                ShowLinks = false,
                // Related entities are read with $expand and counts with $count=true; navigation paths
                // (/Parts(1)/BomLines) and /$count segments are not implemented, so they are not advertised.
                EnableNavigationPropertyPath = false,
                EnableDollarCountPath = false,
            });

            // The OpenAPI writer writes synchronously, which Kestrel forbids on the response stream: buffer first.
            using var buffer = new MemoryStream();
            await document.SerializeAsJsonAsync(buffer, OpenApiSpecVersion.OpenApi3_1, context.RequestAborted);
            buffer.Position = 0;
            context.Response.ContentType = "application/json";
            await buffer.CopyToAsync(context.Response.Body, context.RequestAborted);
        }).ExcludeFromDescription();
    }
}
