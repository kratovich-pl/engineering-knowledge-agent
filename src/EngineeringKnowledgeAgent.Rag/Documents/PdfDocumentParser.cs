using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace EngineeringKnowledgeAgent.Rag.Documents;

/// <summary>
/// Extracts paragraphs page by page, in content-stream order. Tuned for the DOE handbooks:
/// the running header becomes the section of the page and the page footer is dropped.
/// </summary>
public static partial class PdfDocumentParser
{
    public static ParsedDocument Parse(byte[] content, string fallbackTitle)
    {
        using var pdf = PdfDocument.Open(content);
        var options = new ContentOrderTextExtractor.Options { SeparateParagraphsWithDoubleNewline = true };
        var blocks = new List<TextBlock>();

        foreach (var page in pdf.GetPages())
        {
            var text = ContentOrderTextExtractor.GetText(page, options);
            blocks.AddRange(ParsePage(text, page.Number));
        }

        var title = pdf.Information.Title;
        return new ParsedDocument(new DocumentMetadata(string.IsNullOrWhiteSpace(title) ? fallbackTitle : title.Trim()), blocks);
    }

    internal static IEnumerable<TextBlock> ParsePage(string text, int pageNumber)
    {
        var paragraphs = BlankLines().Split(text.ReplaceLineEndings("\n"))
            .Select(p => string.Join('\n', p.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !Footer().IsMatch(l))))
            .Where(p => p.Length > 0)
            .ToList();

        // Pages that carry no information: separators and tables of contents (dot leaders).
        if (paragraphs.Count == 0
            || text.Contains("Intentionally Left Blank", StringComparison.OrdinalIgnoreCase)
            || DotLeader().Count(text) >= 5)
        {
            return [];
        }

        IReadOnlyList<string> headings = [];
        if (paragraphs.Count > 1 && IsRunningHeader(paragraphs[0]))
        {
            headings = ParseHeader(paragraphs[0]);
            paragraphs.RemoveAt(0);

            // Lists of figures and tables only repeat captions.
            if (headings.Any(h => h.StartsWith("LIST OF ", StringComparison.Ordinal)))
            {
                return [];
            }
        }

        return paragraphs.Select(p => new TextBlock(p, headings, pageNumber));
    }

    // The header holds the chapter ("Pumps") and the section in capitals ("CENTRIFUGAL PUMP OPERATION").
    // Left and right pages print them in opposite order, so they are told apart by their case.
    private static List<string> ParseHeader(string header)
    {
        var words = DocumentCode().Replace(header, " ").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var chapter = string.Join(' ', words.Where(w => !IsCapitals(w)));
        var section = string.Join(' ', words.Where(IsCapitals));
        return [.. new[] { chapter, section }.Where(part => part.Length > 0)];
    }

    // "(RTDs)" is an abbreviation inside a capitalised section name.
    private static bool IsCapitals(string word) =>
        !word.Any(char.IsLower) || (word.StartsWith('(') && word.Count(char.IsUpper) >= 2);

    // A running header is short, has no sentence punctuation and contains an all-capitals section name.
    private static bool IsRunningHeader(string paragraph) =>
        paragraph.Length <= 200
        && !paragraph.TrimEnd().EndsWith('.')
        && CapitalisedRun().IsMatch(paragraph);

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex BlankLines();

    // For example "IC-01 Page 2 Rev. 0" or "Rev. 0 Page 3 IC-01".
    [GeneratedRegex(@"^(?=.*Rev\.\s*\d)(?=.*Page\s+[0-9ivxl]+).{0,60}$")]
    private static partial Regex Footer();

    [GeneratedRegex(@"(\.\s?){8,}")]
    private static partial Regex DotLeader();

    [GeneratedRegex(@"DOE-HDBK-\d{4}(/\d)?(\p{Pd}\d{2})?")]
    private static partial Regex DocumentCode();

    [GeneratedRegex(@"\b[A-Z]{2,}[,]?\s+(AND\s+|OF\s+)?[A-Z]{2,}\b|^[A-Z]{4,}\b")]
    private static partial Regex CapitalisedRun();
}
