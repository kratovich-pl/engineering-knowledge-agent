namespace EngineeringKnowledgeAgent.Rag.Tests;

internal static class Corpus
{
    /// <summary>The corpus folder of the repository the tests were built from.</summary>
    public static string Root { get; } = Find();

    private static string Find()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EngineeringKnowledgeAgent.slnx")))
            {
                return Path.Combine(directory.FullName, "corpus");
            }
        }

        throw new DirectoryNotFoundException("Repository root not found.");
    }
}
