using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Data.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(EngineeringKnowledgeAgent.Agent.Tests.SeededPlmApi))]

namespace EngineeringKnowledgeAgent.Agent.Tests;

/// <summary>The real PLM API over a seeded SQL Server database, so the OData queries of the tools are verified.</summary>
public sealed class SeededPlmApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();
    private string _connectionString = string.Empty;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        _connectionString = new SqlConnectionStringBuilder(_container.GetConnectionString()) { InitialCatalog = "plm_agent_tests" }
            .ConnectionString;
        await using var db = new PlmDbContext(new DbContextOptionsBuilder<PlmDbContext>().UseSqlServer(_connectionString).Options);
        await db.Database.MigrateAsync();
        await PlmSeeder.SeedAsync(db, CancellationToken.None);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _container.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Plm", _connectionString);
}
