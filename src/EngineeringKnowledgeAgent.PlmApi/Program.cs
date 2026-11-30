using EngineeringKnowledgeAgent.PlmApi.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// Connection string "Plm" comes from user secrets / environment (ConnectionStrings__Plm),
// never from committed config — it contains the SQL Server password.
builder.Services.AddDbContext<PlmDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Plm")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");

await app.RunAsync();
