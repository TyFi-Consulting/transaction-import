using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TyFi.TransactionImport.Tests;

public sealed class MintParserTests
{
    private const string Header = "\"Date\",\"Description\",\"Original Description\",\"Amount\",\"Transaction Type\",\"Category\",\"Account Name\",\"Labels\",\"Notes\"";

    [Fact]
    public void Takes_the_sign_from_the_transaction_type_for_every_account()
    {
        var raw = new RawStatement("Mint", Header, [
            "\"3/4/2025\",\"Books, used\",\"Bookstore\",\"10.25\",\"debit\",\"Shopping\",\"Cash\",\"\",\"\"",
            "3/5/2025,Deposit,Transfer,12,credit,,chequing personal,,",
            "3/6/2025,Adjustment,Transfer,3,debit,,chequing personal,,",
            "3/7/2025,Refund,,4,Credit,,Some Card,,"
        ]);
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var parser = Assert.Single(services.GetServices<IStatementParser>(), candidate => candidate.Format == "Mint");

        var parsed = parser.Parse(raw);

        Assert.Null(parsed.AccountHint);
        Assert.Null(parsed.Institution);
        Assert.Null(parsed.ClosingBalance);
        Assert.Equal(new ParsedTransaction(new DateOnly(2025, 3, 4), -10.25m, "CAD", "Books, used", null, "Cash"), parsed.Transactions[0]);
        Assert.Equal(new[] { -10.25m, 12m, -3m, 4m }, parsed.Transactions.Select(row => row.Amount));
        Assert.Equal(["Cash", "chequing personal", "chequing personal", "Some Card"], parsed.Transactions.Select(row => row.AccountHint));
    }

    [Theory]
    [InlineData("")]
    [InlineData("transfer")]
    public void A_missing_or_unknown_transaction_type_reports_only_the_position(string type)
    {
        var parser = new MintParser(new AmountParser(), new StatementDateParser());
        var raw = new RawStatement("Mint", Header, ["3/4/2025,Books,,5,debit,,Cash,,", "3/5/2025,Private merchant,,5," + type + ",,Cash,,"]);

        var error = Assert.Throws<StatementRecordException>(() => parser.Parse(raw));

        Assert.Equal(1, error.RecordIndex);
        Assert.DoesNotContain("Private merchant", error.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Mint")]
    [InlineData("Tangerine")]
    public void Stored_mint_format_is_not_a_new_upload_format(string? hint)
    {
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var file = new StatementFile(Header + "\n3/4/2025,Books,,5,debit,,Cash,,", hint);

        Assert.DoesNotContain(services.GetServices<IStatementReader>(), reader => reader.CanRead(file));
    }

    [Fact]
    public void Invalid_stored_row_reports_only_its_position()
    {
        var parser = new MintParser(new AmountParser(), new StatementDateParser());
        var raw = new RawStatement("Mint", Header, ["3/4/2025,Books,,5,debit,,Cash,,", "3/5/2025,Private merchant,,bad,debit,,Cash,,"]);

        var error = Assert.Throws<StatementRecordException>(() => parser.Parse(raw));

        Assert.Equal(1, error.RecordIndex);
        Assert.Null(error.InnerException);
        Assert.DoesNotContain("Private merchant", error.ToString());
    }
}