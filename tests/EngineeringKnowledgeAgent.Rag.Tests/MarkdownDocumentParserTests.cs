using EngineeringKnowledgeAgent.Rag.Documents;

namespace EngineeringKnowledgeAgent.Rag.Tests;

public class MarkdownDocumentParserTests
{
    [Fact]
    public void Reads_front_matter_and_heading_paths()
    {
        const string Markdown = """
            ---
            number: DOC-1
            revision: B
            title: Seal replacement
            type: Procedure
            state: Released
            parts: [PUR-30088, ASM-10002]
            ---

            # Seal replacement

            Intro.

            ## Procedure

            ### Removal

            1. Remove the guard.
            2. Pull out the unit.

            ```
            # not a heading

            still code
            ```

            ## Records

            Record the date.
            """;

        var document = MarkdownDocumentParser.Parse(Markdown, "fallback");

        Assert.Equal("Seal replacement", document.Metadata.Title);
        Assert.Equal("DOC-1", document.Metadata.Number);
        Assert.Equal("B", document.Metadata.Revision);
        Assert.Equal(["PUR-30088", "ASM-10002"], document.Metadata.Parts);
        Assert.Equal(4, document.Blocks.Count);
        Assert.Empty(document.Blocks[0].Headings);
        Assert.Equal(["Procedure", "Removal"], document.Blocks[1].Headings);
        Assert.Contains("# not a heading\n\nstill code", document.Blocks[2].Text, StringComparison.Ordinal);
        Assert.Equal(["Records"], document.Blocks[3].Headings);
    }

    [Fact]
    public void Without_front_matter_the_first_heading_is_the_title()
    {
        var document = MarkdownDocumentParser.Parse("# Torques\r\n\r\nText.", "fallback");

        Assert.Equal("Torques", document.Metadata.Title);
        Assert.Equal("Text.", Assert.Single(document.Blocks).Text);
    }
}
