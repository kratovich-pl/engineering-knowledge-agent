using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Data.Seed;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// Connection string "Plm" comes from user secrets / environment (ConnectionStrings__Plm),
// never from committed config — it contains the SQL Server password.
// Seeding runs after migrations (`dotnet ef database update`) and only fills an empty database.
builder.Services.AddDbContext<PlmDbContext>(options => options
    .UseSqlServer(builder.Configuration.GetConnectionString("Plm"))
    .UseSeeding((context, _) => PlmSeeder.Seed(context))
    .UseAsyncSeeding((context, _, cancellationToken) => PlmSeeder.SeedAsync(context, cancellationToken)));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");

await app.RunAsync();
