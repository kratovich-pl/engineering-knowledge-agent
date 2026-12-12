using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Data.Seed;
using EngineeringKnowledgeAgent.PlmApi.OData;
using EngineeringKnowledgeAgent.Telemetry;
using Microsoft.AspNetCore.OData;
using Microsoft.EntityFrameworkCore;
using Microsoft.OData.UriParser;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.AddTelemetry("eka-plm-api", tracing => tracing.AddAspNetCoreInstrumentation(
    options => options.Filter = context => context.Request.Path != "/health"));
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);

var edmModel = PlmEdmModel.Build();
builder.Services.AddControllers().AddOData(options => options
    .Select().Filter().Expand().OrderBy().Count().SetMaxTop(PlmEdmModel.MaxPageSize)
    .AddRouteComponents(PlmEdmModel.RoutePrefix, edmModel, services =>
        // Friendlier URLs for people and LLM tools: State eq 'Released' instead of
        // State eq Plm.LifecycleState'Released', case-insensitive names, WhereUsed() without namespace.
        services.AddSingleton<ODataUriResolver>(new StringAsEnumResolver { EnableCaseInsensitive = true })));

// Connection string "Plm" comes from user secrets / environment (ConnectionStrings__Plm),
// never from committed config — it contains the SQL Server password.
// Seeding runs after migrations (`dotnet ef database update`) and only fills an empty database.
builder.Services.AddDbContext<PlmDbContext>(options => options
    .UseSqlServer(builder.Configuration.GetConnectionString("Plm"))
    .UseSeeding((context, _) => PlmSeeder.Seed(context))
    .UseAsyncSeeding((context, _, cancellationToken) => PlmSeeder.SeedAsync(context, cancellationToken)));

var app = builder.Build();

// `--migrate` brings the database up to date (and seeds an empty one), then exits. Docker Compose runs it before
// the API starts; on a developer machine `dotnet ef database update` does the same.
if (args.Contains("--migrate"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<PlmDbContext>().Database.MigrateAsync();
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapODataOpenApi(edmModel); // OData also serves its own $metadata at /odata/$metadata
}

app.MapHealthChecks("/health");
app.MapControllers();

await app.RunAsync();
