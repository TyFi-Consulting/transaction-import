using Moq;
using Xunit;

namespace TyFi.TransactionImport.Tests;

public class HelperTests
{
    [Theory]
    [InlineData("20250304")]
    [InlineData("2025-03-04")]
    [InlineData("3/4/2025")]
    public void Reads_statement_date(string raw) => Assert.Equal(new DateOnly(2025, 3, 4), new StatementDateParser().Parse(raw));

    [Fact]
    public void Reads_signed_decimal() => Assert.Equal(-1234.56m, new AmountParser().Parse("-1,234.56"));

    [Theory]
    [InlineData("RBC", "Transaction Date,Description 1,CAD$,USD$", "DATE,Books,AMOUNT,")]
    [InlineData("Simplii", "Date,Transaction Details,Funds Out,Funds In", "DATE,Books,,AMOUNT")]
    [InlineData("Tangerine", "Date,Description,Amount", "DATE,Books,AMOUNT")]
    [InlineData("PayPal", "Date,Name,Type,Currency,Net,Transaction ID", "DATE,Books,Payment,CAD,AMOUNT,TEST-ID")]
    public void Csv_parser_builds_from_helper_results(string format, string header, string raw)
    {
        var dates = new Mock<IStatementDateParser>(MockBehavior.Strict);
        var amounts = new Mock<IAmountParser>(MockBehavior.Strict);
        var date = new DateOnly(2025, 3, 4);
        dates.Setup(helper => helper.Parse("DATE")).Returns(date);
        amounts.Setup(helper => helper.Parse("AMOUNT")).Returns(42.35m);
        IStatementParser parser = format switch
        {
            "RBC" => new RbcParser(amounts.Object, dates.Object),
            "Simplii" => new SimpliiParser(amounts.Object, dates.Object),
            "Tangerine" => new TangerineParser(amounts.Object, dates.Object),
            _ => new PayPalParser(amounts.Object, dates.Object)
        };
        var result = Assert.Single(parser.Parse(new RawStatement(format, header, [raw])).Transactions);
        Assert.Equal(new ParsedTransaction(date, 42.35m, "CAD", "Books", format == "PayPal" ? "TEST-ID" : null), result);
        dates.VerifyAll();
        amounts.VerifyAll();
    }

    [Fact]
    public void Pipeline_passes_each_result_to_next_step()
    {
        var input = Array.Empty<TransactionDraft>();
        var intermediate = new List<TransactionDraft>();
        var output = new List<TransactionDraft>();
        var context = new ImportContext("target", "upload", true, []);
        var first = new Mock<IEnrichmentStep>(MockBehavior.Strict);
        var second = new Mock<IEnrichmentStep>(MockBehavior.Strict);
        first.Setup(step => step.Apply(input, context)).Returns(intermediate);
        second.Setup(step => step.Apply(intermediate, context)).Returns(output);
        Assert.Same(output, new EnrichmentPipeline([first.Object, second.Object]).Apply(input, context));
        first.VerifyAll();
        second.VerifyAll();
    }
}