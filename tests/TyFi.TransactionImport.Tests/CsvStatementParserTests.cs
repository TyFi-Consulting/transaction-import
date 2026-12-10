using Xunit;

namespace TyFi.TransactionImport.Tests;

public sealed class CsvStatementParserTests
{
    [Fact]
    public void ParseRejectsTwoRecordsStoredAtOnePosition()
    {
        var parser = new SimpliiParser(new AmountParser(), new StatementDateParser());
        var statement = new RawStatement("Simplii", "Date,Transaction Details,Funds Out,Funds In",
            ["2026-01-02,Private merchant,1,\n2026-01-03,Another merchant,2,", ""]);

        var error = Assert.Throws<StatementRecordException>(() => parser.Parse(statement));

        Assert.Equal(0, error.RecordIndex);
        Assert.DoesNotContain("merchant", error.ToString());
    }
}