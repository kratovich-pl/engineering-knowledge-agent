using EngineeringKnowledgeAgent.Rag.Chunking;
using EngineeringKnowledgeAgent.Rag.Documents;

namespace EngineeringKnowledgeAgent.Rag.Tests;

public class ChunkerTests
{
    private static readonly ChunkingOptions Options = new() { MaxTokens = 50, OverlapTokens = 15 }; // 200 and 60 characters

    [Fact]
    public void Does_not_mix_top_level_sections()
    {
        var chunks = Chunker.Split([new("First.", ["A"]), new("Second.", ["B"])], Options);

        Assert.Equal(["A", "B"], chunks.Select(c => c.Section));
    }

    [Fact]
    public void Merges_small_subsections_and_keeps_their_headings_in_the_text()
    {
        var chunk = Assert.Single(Chunker.Split(
            [new("Remove it.", ["Procedure", "Removal"]), new("Fit it.", ["Procedure", "Installation"])],
            Options));

        Assert.Equal("Procedure", chunk.Section);
        Assert.Equal("Removal\nRemove it.\n\nInstallation\nFit it.", chunk.Content);
    }

    [Fact]
    public void Splits_long_sections_with_overlap_and_a_page_range()
    {
        var blocks = Enumerable.Range(1, 8)
            .Select(i => new TextBlock($"Paragraph number {i} of the section.", ["A"], Page: i))
            .ToList();

        var chunks = Chunker.Split(blocks, Options);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c => Assert.True(c.Content.Length <= 200, c.Content));
        Assert.All(blocks, b => Assert.Contains(chunks, c => c.Content.Contains(b.Text, StringComparison.Ordinal)));
        var lastOfFirst = chunks[0].Content.Split("\n\n")[^1];
        Assert.StartsWith(lastOfFirst, chunks[1].Content, StringComparison.Ordinal);
        Assert.Equal(1, chunks[0].PageStart);
        Assert.Equal(8, chunks[^1].PageEnd);
    }

    [Fact]
    public void Splits_an_oversized_paragraph_by_sentences()
    {
        var text = string.Join(' ', Enumerable.Range(1, 20).Select(i => $"This is sentence number {i}."));

        var chunks = Chunker.Split([new(text, [])], Options);

        Assert.All(chunks, c => Assert.True(c.Content.Length <= 200, c.Content));
        Assert.All(chunks, c => Assert.EndsWith(".", c.Content, StringComparison.Ordinal));
        Assert.Contains("sentence number 20.", chunks[^1].Content, StringComparison.Ordinal);
    }

    [Fact]
    public void Repeats_the_header_row_when_a_table_is_split()
    {
        var rows = Enumerable.Range(1, 20).Select(i => $"| Item {i} | PUR-{30000 + i} |");
        var table = "| Item | Part |\n|---|---|\n" + string.Join('\n', rows);

        var chunks = Chunker.Split([new(table, [])], new ChunkingOptions { MaxTokens = 50, OverlapTokens = 0 });

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c => Assert.StartsWith("| Item | Part |\n|---|---|\n", c.Content, StringComparison.Ordinal));
    }

    [Fact]
    public void Rejects_an_overlap_larger_than_half_a_chunk() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Chunker.Split([], new ChunkingOptions { MaxTokens = 100, OverlapTokens = 60 }));
}
