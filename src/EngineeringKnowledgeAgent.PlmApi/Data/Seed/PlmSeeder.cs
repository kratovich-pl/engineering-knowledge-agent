using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Data.Seed;

/// <summary>
/// Fills an empty PLM database with <see cref="PlmSeedData"/>. Does nothing if any part exists,
/// so it is safe to run on every migration. Hooked into EF Core via UseSeeding/UseAsyncSeeding,
/// which run after <c>dotnet ef database update</c> and <c>Database.Migrate()</c>.
/// </summary>
public static class PlmSeeder
{
    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (await context.Set<Domain.Part>().AnyAsync(cancellationToken))
        {
            return;
        }

        AddSeedData(context);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Synchronous variant: EF Core design-time tools call the sync seeding hook.</summary>
    public static void Seed(DbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Set<Domain.Part>().Any())
        {
            return;
        }

        AddSeedData(context);
        context.SaveChanges();
    }

    private static void AddSeedData(DbContext context)
    {
        var data = PlmSeedData.Create();
        context.AddRange(data.Parts);
        context.AddRange(data.BomLines);
        context.AddRange(data.ChangeRequests);
    }
}
