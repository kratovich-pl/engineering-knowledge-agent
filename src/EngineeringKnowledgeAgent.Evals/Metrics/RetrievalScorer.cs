using System.Text.RegularExpressions;
using EngineeringKnowledgeAgent.Evals.Dataset;
using EngineeringKnowledgeAgent.Rag.Search;

namespace EngineeringKnowledgeAgent.Evals.Metrics;

/// <summary>Which expected passages of a case are among the search results.</summary>
public static partial class RetrievalScorer
{
    /// <summary>
    /// The quotes of the expected sources that no result contains. A source counts as found when its passage
    /// or one of its alternatives is in a chunk of the named document.
    /// </summary>
    public static IReadOnlyList<string> Missing(IEnumerable<ExpectedSource> expected, IReadOnlyList<SearchResult> results)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(results);

        return expected
            .Where(source => !source.Alternatives.Prepend(source).Any(passage => results.Any(r => Contains(r, passage))))
            .Select(source => source.Quote)
            .ToList();
    }

    private static bool Contains(SearchResult result, SourcePassage passage) =>
        string.Equals(result.Citation.SourcePath, passage.Document, StringComparison.OrdinalIgnoreCase)
        && Normalize(result.Content).Contains(Normalize(passage.Quote), StringComparison.Ordinal);

    private static string Normalize(string text) => Whitespace().Replace(text, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
