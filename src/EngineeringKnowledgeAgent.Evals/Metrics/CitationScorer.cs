using System.Text.Json;
using System.Text.RegularExpressions;

namespace EngineeringKnowledgeAgent.Evals.Metrics;

/// <summary>The citations of one answer and those among them that no tool returned.</summary>
public sealed record Citations(int Total, IReadOnlyList<string> Invalid);

/// <summary>
/// Checks in code that every source an answer cites in square brackets was returned by a tool. It does not check
/// that the fact really comes from that source.
/// </summary>
public static partial class CitationScorer
{
    public static Citations Check(string answer, IEnumerable<string> toolResults)
    {
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(toolResults);

        var sources = toolResults.SelectMany(Sources).Select(Parts).ToList();
        var cited = Bracket().Matches(answer)
            .SelectMany(m => m.Groups[1].Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList();
        return new Citations(cited.Count, cited.Where(c => !sources.Any(s => Names(Parts(Label().Replace(c, string.Empty)), s))).ToList());
    }

    // A citation may leave out parts of a source, such as the section, but not the document and not add any.
    private static bool Names(string[] citation, string[] source)
    {
        if (citation.Length == 0 || source.Length == 0 || citation[0] != source[0])
        {
            return false;
        }

        var next = 1;
        foreach (var part in citation.Skip(1))
        {
            next = Array.IndexOf(source, part, next) + 1;
            if (next == 0)
            {
                return false;
            }
        }

        return true;
    }

    private static string[] Parts(string text) => Whitespace().Replace(text, " ").ToUpperInvariant()
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // Every "source" property, at any depth of a result.
    private static List<string> Sources(string result)
    {
        var sources = new List<string>();
        try
        {
            using var json = JsonDocument.Parse(result);
            Collect(json.RootElement, sources);
        }
        catch (JsonException)
        {
            // A result that is not JSON, such as the note about a rejected call, names no source.
        }

        return sources;
    }

    private static void Collect(JsonElement element, List<string> sources)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                Collect(item, sources);
            }
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.NameEquals("source") && property.Value.ValueKind == JsonValueKind.String)
                {
                    sources.Add(property.Value.GetString()!);
                }
                else
                {
                    Collect(property.Value, sources);
                }
            }
        }
    }

    // Not a Markdown link, and not a bracketed formula.
    [GeneratedRegex(@"\[(?!\s*[(\]])([^\[\]]+)\](?!\()")]
    private static partial Regex Bracket();

    // Some models write the name of the field in front of the source.
    [GeneratedRegex(@"^source:\s*", RegexOptions.IgnoreCase)]
    private static partial Regex Label();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
