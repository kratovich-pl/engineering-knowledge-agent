using EngineeringKnowledgeAgent.Evals.Metrics;

namespace EngineeringKnowledgeAgent.Evals.Tests;

public sealed class CitationScorerTests
{
    private static readonly string[] Results =
    [
        """{"passages": [{"source": "DOC-40003 rev A, Safety, page 2", "text": "[DOC-99999]"}]}""",
        """{"source": "PLM BOM of ASM-10002 rev A"}""",
        "The user rejected this call.",
    ];

    [Theory]
    [InlineData("[DOC-40003 rev A, Safety, page 2]")]
    [InlineData("[doc-40003 rev A,  page 2]")]
    [InlineData("[DOC-40003 rev A]")]
    [InlineData("[source: PLM BOM of ASM-10002 rev A]")]
    [InlineData("[DOC-40003 rev A; PLM BOM of ASM-10002 rev A]")]
    public void A_citation_of_a_returned_source_is_valid(string answer) =>
        Assert.Empty(CitationScorer.Check(answer, Results).Invalid);

    [Theory]
    [InlineData("[DOC-40003 rev B]")]
    [InlineData("[DOC-40003 rev A, Temperature Detectors]")]
    [InlineData("[DOC-99999]")]
    [InlineData("[PLM BOM of ASM-10002]")]
    [InlineData("[search_docs]")]
    public void A_citation_no_tool_returned_is_invalid(string answer) =>
        Assert.Single(CitationScorer.Check(answer, Results).Invalid);

    [Fact]
    public void Links_formulas_and_empty_brackets_are_not_citations() => Assert.Equal(
        0, CitationScorer.Check("[the manual](http://x) s = [(Ns - Nr) / Ns] - [ ]", Results).Total);
}
