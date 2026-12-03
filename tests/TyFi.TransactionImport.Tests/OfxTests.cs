using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TyFi.TransactionImport.Tests;

public class OfxTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Reads_transaction_and_ledger_without_rewriting_raw_record(bool sgml)
    {
        string Leaf(string name, string value) => $"<{name}>{value}" + (sgml ? "" : $"</{name}>");
        var row = "<STMTTRN>" + Leaf("TRNAMT", "-12.40") + Leaf("DTPOSTED", "20250104120000[-5:EST]") + Leaf("FITID", "TEST-ID") +
            Leaf("NAME", sgml ? "Books & paper" : "Books &amp; paper") + "</STMTTRN>";
        var file = new StatementFile((sgml ? "OFXHEADER:100\nDATA:OFXSGML\n\n" : "<?xml version=\"1.0\"?>") + "<OFX><CCSTMTRS>" +
            Leaf("CURDEF", "CAD") + "<CCACCTFROM>" + Leaf("ACCTID", "TEST") + "</CCACCTFROM><BANKTRANLIST>" + row + "</BANKTRANLIST><LEDGERBAL>" +
            Leaf("BALAMT", "90.00") + Leaf("DTASOF", "20250105") + "</LEDGERBAL></CCSTMTRS></OFX>");
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var parser = Assert.Single(services.GetServices<IStatementParser>(), parser => parser.CanParse(file));
        var parsed = parser.Parse(file);
        Assert.Equal("TEST", parsed.AccountHint);
        Assert.Equal(new StatementBalance(new(2025, 1, 5), 90m, "CAD"), parsed.ClosingBalance);
        Assert.Equal(new ParsedTransaction(new(2025, 1, 4), -12.40m, "CAD", "Books & paper", "TEST-ID", row, "TEST"), Assert.Single(parsed.Transactions));
    }
}