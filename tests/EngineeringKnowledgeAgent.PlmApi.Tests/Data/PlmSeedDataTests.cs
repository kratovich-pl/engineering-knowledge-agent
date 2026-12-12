using EngineeringKnowledgeAgent.PlmApi.Data.Seed;
using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Tests.Data;

/// <summary>Checks the synthetic data itself; no database needed.</summary>
public sealed class PlmSeedDataTests
{
    private static readonly PlmSeedData Data = PlmSeedData.Create();

    [Fact]
    public void Create_IsDeterministic()
    {
        var again = PlmSeedData.Create();

        Assert.Equal(Snapshot(Data), Snapshot(again));
    }

    [Fact]
    public void Parts_AreEnoughAndUnique()
    {
        Assert.True(Data.Parts.Count >= 200, $"Expected 200+ parts, got {Data.Parts.Count}.");
        Assert.Equal(Data.Parts.Count, Data.Parts.Select(p => (p.Number, p.Revision)).Distinct().Count());
    }

    [Fact]
    public void Products_AreSeveralTopLevelAssemblies()
    {
        var children = Data.BomLines.Select(l => l.Child).ToHashSet();
        var topLevel = Data.BomLines.Select(l => l.Parent).Distinct().Where(p => !children.Contains(p)).ToList();

        Assert.True(topLevel.Count >= 3, $"Expected 3+ products, got {topLevel.Count}.");
        Assert.All(topLevel, p => Assert.Equal(PartType.Assembly, p.Type));
    }

    [Fact]
    public void Bom_IsAcyclicAndMultiLevel()
    {
        var childrenOf = Data.BomLines.ToLookup(l => l.Parent, l => l.Child);

        int Depth(Part part, HashSet<Part> path)
        {
            Assert.True(path.Add(part), $"BOM cycle through {part.Number}.");
            var depth = 1 + childrenOf[part].Select(child => Depth(child, path)).DefaultIfEmpty(0).Max();
            path.Remove(part);
            return depth;
        }

        var maxDepth = Data.Parts.Max(p => Depth(p, []));

        Assert.True(maxDepth >= 4, $"Expected a BOM at least 4 levels deep, got {maxDepth}.");
    }

    [Fact]
    public void Bom_HasComponentsSharedBetweenAssemblies()
    {
        var shared = Data.BomLines
            .GroupBy(l => l.Child)
            .Where(g => g.Select(l => l.Parent).Distinct().Count() >= 2)
            .Select(g => g.Key)
            .ToList();

        Assert.True(shared.Count >= 10, $"Expected 10+ shared components for where-used, got {shared.Count}.");
        Assert.Contains(shared, p => p.Type == PartType.Manufactured);
        Assert.Contains(shared, p => p.Type == PartType.Purchased);
    }

    [Fact]
    public void Bom_IsConsistent()
    {
        Assert.All(Data.BomLines, line =>
        {
            Assert.Equal(PartType.Assembly, line.Parent.Type);
            Assert.Equal(LifecycleState.Released, line.Child.State); // BOMs reference released revisions only
            Assert.True(line.Quantity > 0);
        });
        Assert.Equal(Data.BomLines.Count, Data.BomLines.Select(l => (l.Parent, l.FindNumber)).Distinct().Count());
    }

    [Fact]
    public void Revisions_HaveHistoryAndWorkInProgress()
    {
        var byNumber = Data.Parts.GroupBy(p => p.Number).Where(g => g.Count() > 1).ToList();

        Assert.True(byNumber.Count >= 5, $"Expected 5+ parts with several revisions, got {byNumber.Count}.");
        Assert.All(byNumber, g => Assert.Single(g, p => p.State == LifecycleState.Released));
        Assert.Contains(Data.Parts, p => p.State == LifecycleState.Obsolete);
        Assert.Contains(Data.Parts, p => p.State == LifecycleState.InWork);
    }

    [Fact]
    public void ChangeRequests_AreOpenAndClosed()
    {
        var closedStatuses = new[] { ChangeRequestStatus.Implemented, ChangeRequestStatus.Rejected };

        Assert.Contains(Data.ChangeRequests, cr => closedStatuses.Contains(cr.Status));
        Assert.Contains(Data.ChangeRequests, cr => !closedStatuses.Contains(cr.Status));
        Assert.All(Data.ChangeRequests, cr =>
        {
            Assert.NotEmpty(cr.AffectedParts);
            Assert.Equal(closedStatuses.Contains(cr.Status), cr.ClosedAt is not null);
            Assert.True(cr.ClosedAt is null || cr.ClosedAt > cr.CreatedAt);
        });
    }

    [Fact]
    public void Documents_MatchTheFrontMatterOfTheCorpus()
    {
        var folder = Path.Combine(RepositoryRoot(), "corpus", "synthetic");
        var files = Directory.GetFiles(folder, "*.md").Select(Path.GetFileName).Order(StringComparer.Ordinal);

        Assert.Equal(files, Data.Documents.Select(d => Path.GetFileName(d.SourcePath)).Order(StringComparer.Ordinal));
        Assert.All(Data.Documents, document =>
        {
            var lines = File.ReadAllLines(Path.Combine(folder, Path.GetFileName(document.SourcePath)!));
            Assert.Contains($"number: {document.Number}", lines);
            Assert.Contains($"revision: {document.Revision}", lines);
            Assert.Contains($"title: {document.Title}", lines);
            Assert.Contains($"type: {document.Type}", lines);
            Assert.Contains($"state: {document.State}", lines);
            Assert.Contains($"parts: [{string.Join(", ", document.Parts.Select(p => p.Number))}]", lines);
        });
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EngineeringKnowledgeAgent.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static List<string> Snapshot(PlmSeedData data) =>
    [
        .. data.Parts.Select(p => $"{p.Number}|{p.Revision}|{p.Name}|{p.Type}|{p.State}|{p.Material}|{p.CreatedAt:O}|{p.ModifiedAt:O}"),
        .. data.BomLines.Select(l => $"{l.Parent.Number}/{l.Parent.Revision}|{l.FindNumber}|{l.Child.Number}/{l.Child.Revision}|{l.Quantity}"),
        .. data.ChangeRequests.Select(cr => $"{cr.Number}|{cr.Status}|{cr.CreatedAt:O}|{cr.ClosedAt:O}|{string.Join(",", cr.AffectedParts.Select(p => $"{p.Number}/{p.Revision}"))}"),
        .. data.Documents.Select(d => $"{d.Number}|{d.Revision}|{d.SourcePath}|{d.CreatedAt:O}|{string.Join(",", d.Parts.Select(p => $"{p.Number}/{p.Revision}"))}"),
    ];
}

/// <summary>Seeds a real SQL Server database: the data must satisfy every schema constraint.</summary>
public sealed class PlmSeederTests(SqlServerFixture sql)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Seed_FillsEmptyDatabase_AndIsIdempotent()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        var expected = PlmSeedData.Create();

        await PlmSeeder.SeedAsync(db, Ct);
        db.ChangeTracker.Clear();
        await PlmSeeder.SeedAsync(db, Ct); // second run must not add anything

        Assert.Equal(expected.Parts.Count, await db.Parts.CountAsync(Ct));
        Assert.Equal(expected.BomLines.Count, await db.BomLines.CountAsync(Ct));
        Assert.Equal(expected.ChangeRequests.Count, await db.ChangeRequests.CountAsync(Ct));
        Assert.Equal(expected.Documents.Count, await db.Documents.CountAsync(Ct));
    }

    [Fact]
    public async Task Seed_AddsDocumentsToADatabaseSeededWithoutThem()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        await PlmSeeder.SeedAsync(db, Ct);
        await db.Documents.ExecuteDeleteAsync(Ct);
        db.ChangeTracker.Clear();
        var parts = await db.Parts.CountAsync(Ct);

        await PlmSeeder.SeedAsync(db, Ct);
        db.ChangeTracker.Clear();

        var expected = PlmSeedData.Create().Documents;
        Assert.Equal(parts, await db.Parts.CountAsync(Ct));
        Assert.Equal(expected.Count, await db.Documents.CountAsync(Ct));
        Assert.Equal(expected.Sum(d => d.Parts.Count), await db.Documents.SelectMany(d => d.Parts).CountAsync(Ct));
    }

    [Fact]
    public async Task Seed_SupportsWhereUsedAcrossProducts()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        await PlmSeeder.SeedAsync(db, Ct);

        // The levelling foot is used directly in the pump skid and in the conveyor's support legs.
        var parents = await db.BomLines
            .Where(l => l.Child.Name == "Levelling foot M16 Ø80")
            .Select(l => l.Parent.Name)
            .OrderBy(n => n)
            .ToListAsync(Ct);

        Assert.Equal(["Booster pump skid BPS-2x4", "Support leg 900 mm"], parents);
    }
}
