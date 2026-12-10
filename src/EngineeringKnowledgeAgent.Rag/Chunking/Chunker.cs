using System.Text.RegularExpressions;
using EngineeringKnowledgeAgent.Rag.Documents;

namespace EngineeringKnowledgeAgent.Rag.Chunking;

public sealed record Chunk(string Content, string? Section, int? PageStart, int? PageEnd);

/// <summary>
/// Structure-aware chunking. A chunk never crosses a top-level section. Inside a section whole
/// blocks are packed up to the size limit; only a block that is too large on its own is split
/// (by lines, then sentences, then words). Consecutive chunks of a section overlap.
/// </summary>
public static partial class Chunker
{
    // A rough, model-independent estimate (about 4 characters per token in English).
    // Exact counts are not needed: the embedding model accepts far more than one chunk.
    private const int CharsPerToken = 4;

    private const string Separator = "\n\n";

    public static IReadOnlyList<Chunk> Split(IReadOnlyList<TextBlock> blocks, ChunkingOptions options)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxTokens, 50);
        ArgumentOutOfRangeException.ThrowIfNegative(options.OverlapTokens);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.OverlapTokens, options.MaxTokens / 2);

        var maxChars = options.MaxTokens * CharsPerToken;
        var overlapChars = options.OverlapTokens * CharsPerToken;
        var chunks = new List<Chunk>();

        var start = 0;
        while (start < blocks.Count)
        {
            var end = start + 1;
            while (end < blocks.Count && TopSection(blocks[end]) == TopSection(blocks[start]))
            {
                end++;
            }

            var pieces = blocks.Skip(start).Take(end - start)
                .SelectMany(b => SplitOversized(b.Text, maxChars).Select(text => b with { Text = text }))
                .ToList();
            Pack(pieces, maxChars, overlapChars, chunks);
            start = end;
        }

        return chunks;
    }

    public static int EstimateTokens(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return (text.Length + CharsPerToken - 1) / CharsPerToken;
    }

    private static string? TopSection(TextBlock block) => block.Headings.Count > 0 ? block.Headings[0] : null;

    private static void Pack(List<TextBlock> pieces, int maxChars, int overlapChars, List<Chunk> chunks)
    {
        var current = new List<TextBlock>();
        var added = 0; // blocks in `current` that are not overlap from the previous chunk

        foreach (var piece in pieces)
        {
            if (added > 0 && Length(current) + Separator.Length + Render(piece, current[^1]).Length > maxChars)
            {
                chunks.Add(ToChunk(current));
                current = Overlap(current, overlapChars, maxChars - piece.Text.Length - Separator.Length);
                added = 0;
            }

            current.Add(piece);
            added++;
        }

        if (added > 0)
        {
            chunks.Add(ToChunk(current));
        }
    }

    // Whole trailing blocks if they fit into the overlap budget, otherwise the last sentences of the last block.
    private static List<TextBlock> Overlap(List<TextBlock> previous, int overlapChars, int room)
    {
        var budget = Math.Min(overlapChars, room);
        var overlap = new List<TextBlock>();
        var used = 0;
        for (var i = previous.Count - 1; i >= 0 && used + previous[i].Text.Length <= budget; i--)
        {
            overlap.Insert(0, previous[i]);
            used += previous[i].Text.Length + Separator.Length;
        }

        if (overlap.Count == 0 && budget > 0)
        {
            var last = previous[^1];
            var tail = string.Empty;
            foreach (var sentence in SentenceEnd().Split(last.Text).Reverse())
            {
                if (sentence.Length + tail.Length + 1 > budget)
                {
                    break;
                }

                tail = tail.Length == 0 ? sentence : $"{sentence} {tail}";
            }

            if (tail.Length > 0)
            {
                overlap.Add(last with { Text = tail });
            }
        }

        return overlap;
    }

    // Subsection headings stay in the text, so a chunk that spans several of them keeps the structure.
    private static string Render(TextBlock block, TextBlock? previous)
    {
        var isNewSubsection = block.Headings.Count > 1
            && (previous is null || !previous.Headings.SequenceEqual(block.Headings));
        return isNewSubsection ? $"{block.Headings[^1]}\n{block.Text}" : block.Text;
    }

    private static string Join(List<TextBlock> blocks) =>
        string.Join(Separator, blocks.Select((b, i) => Render(b, i > 0 ? blocks[i - 1] : null)));

    private static int Length(List<TextBlock> blocks) => Join(blocks).Length;

    private static Chunk ToChunk(List<TextBlock> blocks)
    {
        // The section of a chunk is the heading path shared by all of its blocks.
        var path = blocks[0].Headings.ToList();
        foreach (var block in blocks)
        {
            var common = path.Zip(block.Headings).TakeWhile(pair => pair.First == pair.Second).Count();
            path.RemoveRange(common, path.Count - common);
        }

        return new Chunk(
            Join(blocks),
            path.Count > 0 ? string.Join(" > ", path) : null,
            blocks.Min(b => b.Page),
            blocks.Max(b => b.Page));
    }

    private static IEnumerable<string> SplitOversized(string text, int maxChars)
    {
        if (text.Length <= maxChars)
        {
            return [text];
        }

        var lines = text.Split('\n');
        if (lines.Length > 2 && lines[0].StartsWith('|') && lines[1].StartsWith('|'))
        {
            // A Markdown table: repeat the header row in every piece so the cells keep their meaning.
            var header = $"{lines[0]}\n{lines[1]}";
            return Group(lines.Skip(2), "\n", Math.Max(maxChars - header.Length - 1, 1)).Select(rows => $"{header}\n{rows}");
        }

        var units = lines.SelectMany(line => line.Length <= maxChars
            ? [line]
            : SentenceEnd().Split(line).SelectMany(s => s.Length <= maxChars ? [s] : Group(s.Split(' '), " ", maxChars)));
        return Group(units, "\n", maxChars);
    }

    private static IEnumerable<string> Group(IEnumerable<string> units, string separator, int maxChars)
    {
        var current = new List<string>();
        var length = 0;
        foreach (var unit in units)
        {
            if (current.Count > 0 && length + separator.Length + unit.Length > maxChars)
            {
                yield return string.Join(separator, current);
                current.Clear();
                length = 0;
            }

            length += unit.Length + (current.Count > 0 ? separator.Length : 0);
            current.Add(unit);
        }

        if (current.Count > 0)
        {
            yield return string.Join(separator, current);
        }
    }

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceEnd();
}
