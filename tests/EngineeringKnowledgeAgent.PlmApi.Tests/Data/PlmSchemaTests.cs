using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Tests.Data;

public sealed class PlmSchemaTests(SqlServerFixture sql)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Model_HasNoChangesMissingFromMigrations()
    {
        // No database needed: compares the model with the latest migration snapshot.
        using var context = SqlServerFixture.CreateContext("Server=unused;Database=unused");

        Assert.False(context.Database.HasPendingModelChanges(), "Run `dotnet ef migrations add` for the model change.");
    }

    [Fact]
    public async Task Migrations_ApplyToEmptyDatabase()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);

        var applied = await db.Database.GetAppliedMigrationsAsync(Ct);

        Assert.Equal(db.Database.GetMigrations(), applied);
    }

    [Fact]
    public async Task Part_NumberAndRevision_AreUnique()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        db.Parts.Add(NewPart("P-1000", "A"));
        db.Parts.Add(NewPart("P-1000", "B")); // next revision of the same part is fine
        await db.SaveChangesAsync(Ct);

        db.Parts.Add(NewPart("P-1000", "A"));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Bom_SupportsMultipleLevels_AndWhereUsed()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        var pump = NewPart("ASM-100", "A", PartType.Assembly);
        var motor = NewPart("ASM-200", "A", PartType.Assembly);
        var bearing = NewPart("PRT-300", "A", PartType.Purchased);
        db.BomLines.AddRange(
            new BomLine { Parent = pump, Child = motor, FindNumber = 10, Quantity = 1 },
            new BomLine { Parent = pump, Child = bearing, FindNumber = 20, Quantity = 2 },
            new BomLine { Parent = motor, Child = bearing, FindNumber = 10, Quantity = 1 });
        await db.SaveChangesAsync(Ct);
        db.ChangeTracker.Clear();

        var loadedPump = await db.Parts
            .Include(p => p.BomLines).ThenInclude(l => l.Child)
            .ThenInclude(c => c.BomLines).ThenInclude(l => l.Child)
            .SingleAsync(p => p.Number == "ASM-100", Ct);
        var level2 = loadedPump.BomLines.Single(l => l.FindNumber == 10).Child.BomLines.Single();
        var whereUsed = await db.BomLines
            .Where(l => l.Child.Number == "PRT-300")
            .Select(l => l.Parent.Number)
            .OrderBy(n => n)
            .ToListAsync(Ct);

        Assert.Equal("PRT-300", level2.Child.Number);
        Assert.Equal(["ASM-100", "ASM-200"], whereUsed);
    }

    [Fact]
    public async Task BomLine_FindNumber_IsUniquePerParent()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        var parent = NewPart("ASM-100", "A", PartType.Assembly);
        db.BomLines.AddRange(
            new BomLine { Parent = parent, Child = NewPart("PRT-1", "A"), FindNumber = 10, Quantity = 1 },
            new BomLine { Parent = parent, Child = NewPart("PRT-2", "A"), FindNumber = 10, Quantity = 1 });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task BomLine_Quantity_MustBePositive(decimal quantity)
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        db.BomLines.Add(new BomLine
        {
            Parent = NewPart("ASM-100", "A", PartType.Assembly),
            Child = NewPart("PRT-1", "A"),
            FindNumber = 10,
            Quantity = quantity,
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task BomLine_CannotReferenceItsOwnParent()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        var part = NewPart("ASM-100", "A", PartType.Assembly);
        db.BomLines.Add(new BomLine { Parent = part, Child = part, FindNumber = 10, Quantity = 1 });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Part_UsedInBom_CannotBeDeleted()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        db.BomLines.Add(new BomLine
        {
            Parent = NewPart("ASM-100", "A", PartType.Assembly),
            Child = NewPart("PRT-1", "A"),
            FindNumber = 10,
            Quantity = 1,
        });
        await db.SaveChangesAsync(Ct);
        db.ChangeTracker.Clear();

        var deleted = db.Parts.Where(p => p.Number == "PRT-1").ExecuteDeleteAsync(Ct);

        await Assert.ThrowsAnyAsync<Exception>(() => deleted);
        Assert.Equal(2, await db.Parts.CountAsync(Ct));
    }

    [Fact]
    public async Task ChangeRequest_AndDocuments_LinkToParts()
    {
        await using var db = await sql.CreateMigratedContextAsync(Ct);
        var part = NewPart("PRT-1", "A");
        var document = new Document
        {
            Number = "DOC-1",
            Revision = "A",
            Title = "Bearing datasheet",
            Type = DocumentType.Datasheet,
            SourcePath = "synthetic/prt-1-datasheet.md",
        };
        var changeRequest = new ChangeRequest
        {
            Number = "CR-000001",
            Title = "Replace bearing supplier",
            RequestedBy = "engineer@example.com",
            Priority = ChangeRequestPriority.High,
        };
        part.Documents.Add(document);
        changeRequest.AffectedParts.Add(part);
        db.ChangeRequests.Add(changeRequest);
        await db.SaveChangesAsync(Ct);
        db.ChangeTracker.Clear();

        var loaded = await db.Parts
            .Include(p => p.Documents)
            .Include(p => p.ChangeRequests)
            .SingleAsync(Ct);

        Assert.Equal("DOC-1", Assert.Single(loaded.Documents).Number);
        var cr = Assert.Single(loaded.ChangeRequests);
        Assert.Equal(ChangeRequestStatus.New, cr.Status);
        Assert.Equal(ChangeRequestPriority.High, cr.Priority);
    }

    private static Part NewPart(string number, string revision, PartType type = PartType.Manufactured) => new()
    {
        Number = number,
        Revision = revision,
        Name = $"Part {number}",
        Type = type,
        State = LifecycleState.InWork,
    };
}
