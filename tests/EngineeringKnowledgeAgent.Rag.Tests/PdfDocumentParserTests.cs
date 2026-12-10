using EngineeringKnowledgeAgent.Rag.Documents;

namespace EngineeringKnowledgeAgent.Rag.Tests;

public class PdfDocumentParserTests
{
    [Fact]
    public void Running_header_becomes_the_section_and_the_footer_is_dropped()
    {
        const string Page = "RESISTANCE TEMPERATURE DETECTORS (RTDs) Temperature Detectors\n\nRTD elements are made of platinum.\n\nIC-01 Page 2 Rev. 0";

        var block = Assert.Single(PdfDocumentParser.ParsePage(Page, 20));

        Assert.Equal("RTD elements are made of platinum.", block.Text);
        Assert.Equal(["Temperature Detectors", "RESISTANCE TEMPERATURE DETECTORS (RTDs)"], block.Headings);
        Assert.Equal(20, block.Page);
    }

    [Theory]
    [InlineData("CENTRIFUGAL PUMP OPERATION DOE-HDBK-1018/1-93 Pumps")]
    [InlineData("Pumps DOE-HDBK-1018/1-93 CENTRIFUGAL PUMP OPERATION")]
    public void Left_and_right_pages_give_the_same_section(string header)
    {
        var block = Assert.Single(PdfDocumentParser.ParsePage($"{header}\n\nCavitation damages the impeller.", 1));

        Assert.Equal(["Pumps", "CENTRIFUGAL PUMP OPERATION"], block.Headings);
    }

    [Theory]
    [InlineData("Valves\n\nIntentionally Left Blank.")]
    [InlineData("A . . . . . . . . . . 1\nB . . . . . . . . . . 2\nC . . . . . . . . . . 3\nD . . . . . . . . . . 4\nE . . . . . . . . . . 5")]
    [InlineData("LIST OF FIGURES Pumps\n\nFigure 1 Centrifugal Pump")]
    [InlineData("   ")]
    public void Skips_pages_without_content(string page) => Assert.Empty(PdfDocumentParser.ParsePage(page, 1));

    [Fact]
    public void Extracts_a_handbook_from_the_corpus()
    {
        var path = Path.Combine(Corpus.Root, "public", "doe-hdbk-1018-1-93-mechanical-science-vol1.pdf");

        var document = PdfDocumentParser.Parse(File.ReadAllBytes(path), "fallback");

        Assert.Contains(document.Blocks, b => b.Text.Contains("cavitation", StringComparison.OrdinalIgnoreCase));
        Assert.All(document.Blocks, b => Assert.InRange(b.Page!.Value, 1, 122));
    }
}
