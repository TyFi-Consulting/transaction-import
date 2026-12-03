using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TyFi.TransactionImport.Tests;

public class CsvTests
{
    [Theory]
    [InlineData("Transaction Date,Description 1,Account Number,CAD$,USD$", "2025-03-04,Books,SYNTHETIC,,-10,", "USD", "Books", null, "SYNTHETIC")]
    [InlineData("Date,Transaction Details,Funds Out,Funds In", "2025-03-04,\"Books, used\",10,", "CAD", "Books, used", null, null)]
    [InlineData("Date,Transaction,Name,Amount", "2025-03-04,Debit,Books,-10", "CAD", "Books", null, null)]
    [InlineData("Date,Type,Name,Currency,Net,Transaction ID", "2025-03-04,Payment,Books,USD,-10,SYNTHETIC", "USD", "Books", "SYNTHETIC", null)]
    public void Reads_synthetic_statement(string header, string raw, string currency, string description, string? id, string? account)
    {
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var file = new StatementFile(header + "\n" + raw);
        var parsed = Assert.Single(services.GetServices<IStatementParser>(), parser => parser.CanParse(file)).Parse(file);
        Assert.Equal(account, parsed.AccountHint);
        Assert.Equal(new ParsedTransaction(new(2025, 3, 4), -10m, currency, description, id, raw, account), Assert.Single(parsed.Transactions));
    }
}