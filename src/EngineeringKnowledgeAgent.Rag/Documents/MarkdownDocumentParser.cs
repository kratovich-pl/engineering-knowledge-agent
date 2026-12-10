using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace EngineeringKnowledgeAgent.Rag.Documents;

/// <summary>
/// Splits Markdown into blocks (separated by blank lines) with their heading path.
/// The level-1 heading is the document title, so it is not part of the path.
/// </summary>
public static partial class MarkdownDocumentParser
{
    public static ParsedDocument Parse(string markdown, string fallbackTitle)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var lines = markdown.ReplaceLineEndings("\n").TrimStart('\uFEFF').Split('\n');
        var (frontMatter, start) = ReadFrontMatter(lines);

        var blocks = new List<TextBlock>();
        var headings = new List<(int Level, string Text)>();
        var current = new List<string>();
        string? title = null;
        var inFence = false;

        void Flush()
        {
            if (current.Count > 0)
            {
                blocks.Add(new TextBlock(string.Join('\n', current), [.. headings.Select(h => h.Text)]));
                current.Clear();
            }
        }

        foreach (var line in lines.Skip(start))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
            }

            var heading = inFence ? Match.Empty : Heading().Match(line);
            if (heading.Success)
            {
                Flush();
                var level = heading.Groups[1].Length;
                var text = heading.Groups[2].Value.Trim();
                if (level == 1)
                {
                    title ??= text;
                    headings.Clear();
                }
                else
                {
                    headings.RemoveAll(h => h.Level >= level);
                    headings.Add((level, text));
                }
            }
            else if (!inFence && string.IsNullOrWhiteSpace(line))
            {
                Flush();
            }
            else
            {
                current.Add(line.TrimEnd());
            }
        }

        Flush();

        var metadata = new DocumentMetadata(frontMatter?.Title ?? title ?? fallbackTitle)
        {
            Number = frontMatter?.Number,
            Revision = frontMatter?.Revision,
            Type = frontMatter?.Type,
            State = frontMatter?.State,
            Parts = frontMatter?.Parts ?? [],
        };
        return new ParsedDocument(metadata, blocks);
    }

    private static (FrontMatter? FrontMatter, int BodyStart) ReadFrontMatter(string[] lines)
    {
        if (lines.Length == 0 || lines[0] != "---")
        {
            return (null, 0);
        }

        var end = Array.IndexOf(lines, "---", 1);
        if (end < 0)
        {
            return (null, 0);
        }

        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();
        return (deserializer.Deserialize<FrontMatter>(string.Join('\n', lines[1..end])), end + 1);
    }

    [GeneratedRegex(@"^(#{1,6})\s+(.+?)\s*#*$")]
    private static partial Regex Heading();

    private sealed class FrontMatter
    {
        public string? Number { get; set; }

        public string? Revision { get; set; }

        public string? Title { get; set; }

        public string? Type { get; set; }

        public string? State { get; set; }

        public List<string>? Parts { get; set; }
    }
}
