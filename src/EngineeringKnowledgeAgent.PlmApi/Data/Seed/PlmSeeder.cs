using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Data.Seed;

/// <summary>
/// Fills an empty PLM database with <see cref="PlmSeedData"/>. A database that already has parts only
/// gets the documents, if it has none. Safe to run on every migration. Hooked into EF Core via
/// UseSeeding/UseAsyncSeeding, which run after <c>dotnet ef database update</c> and <c>Database.Migrate()</c>.
/// </summary>
public static class PlmSeeder
{
    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!await context.Set<Part>().AnyAsync(cancellationToken))
        {
            AddSeedData(context);
        }
        else if (!await context.Set<Document>().AnyAsync(cancellationToken))
        {
            AddDocuments(context, await context.Set<Part>().Where(p => p.State == LifecycleState.Released).ToListAsync(cancellationToken));
        }
        else
        {
            return;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Synchronous variant: EF Core design-time tools call the sync seeding hook.</summary>
    public static void Seed(DbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.Set<Part>().Any())
        {
            AddSeedData(context);
        }
        else if (!context.Set<Document>().Any())
        {
            AddDocuments(context, [.. context.Set<Part>().Where(p => p.State == LifecycleState.Released)]);
        }
        else
        {
            return;
        }

        context.SaveChanges();
    }

    private static void AddSeedData(DbContext context)
    {
        var data = PlmSeedData.Create();
        context.AddRange(data.Parts);
        context.AddRange(data.BomLines);
        context.AddRange(data.ChangeRequests);
        context.AddRange(data.Documents);
    }

    // Links the documents to the parts already stored instead of the freshly built ones.
    private static void AddDocuments(DbContext context, List<Part> releasedParts)
    {
        var stored = releasedParts.ToLookup(p => p.Number);
        foreach (var document in PlmSeedData.Create().Documents)
        {
            var numbers = document.Parts.Select(p => p.Number).ToList();
            document.Parts.Clear();
            foreach (var part in numbers.SelectMany(n => stored[n]))
            {
                document.Parts.Add(part);
            }

            context.Add(document);
        }
    }
}
