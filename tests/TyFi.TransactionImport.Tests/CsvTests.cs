using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TyFi.TransactionImport.Tests;

public class CsvTests
{
    private static (RawStatement Raw, ParsedStatement Parsed) Import(string content, string? hint = null)
    {
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var file = new StatementFile(content, hint);
        var raw = Assert.Single(services.GetServices<IStatementReader>(), reader => reader.CanRead(file)).Read(file);
        var parsed = Assert.Single(services.GetServices<IStatementParser>(), parser => parser.Format == raw.Format).Parse(raw);
        return (raw, parsed);
    }

    [Theory]
    [InlineData("RBC", "Transaction Date,Description 1,Account Number,CAD$,USD$", "2025-03-04,Books,SYNTHETIC,,-10,", "USD", "Books", null, "SYNTHETIC")]
    [InlineData("Simplii", "Date,Transaction Details,Funds Out,Funds In", "2025-03-04,\"Books, used\",10,", "CAD", "Books, used", null, null)]
    [InlineData("Tangerine", "Date,Transaction,Name,Amount", "2025-03-04,Debit,Books,-10", "CAD", "Books", null, null)]
    [InlineData("PayPal", "Date,Type,Name,Currency,Net,Transaction ID", "2025-03-04,Payment,Books,USD,-10,SYNTHETIC", "USD", "Books", "SYNTHETIC", null)]
    public void Reads_then_parses_a_synthetic_statement(string format, string header, string record, string currency, string description, string? id, string? account)
    {
        var (raw, parsed) = Import(header + "\n" + record);

        Assert.Equal(format, raw.Format);
        Assert.Equal(header, raw.Header);
        Assert.Equal([record], raw.Records);
        Assert.Equal(account, parsed.AccountHint);
        Assert.Equal(format, parsed.Institution);
        Assert.Equal(new ParsedTransaction(new(2025, 3, 4), -10m, currency, description, id, account), Assert.Single(parsed.Transactions));
    }

    [Fact]
    public void A_record_is_what_the_csv_reader_delimits_not_a_line()
    {
        var quoted = "2025-03-04,\"Books\nand paper\",10,";

        var (raw, parsed) = Import("Date,Transaction Details,Funds Out,Funds In\r\n" + quoted + "\r\n2025-03-05,Pens,,5\r\n");

        Assert.Equal([quoted, "2025-03-05,Pens,,5"], raw.Records);
        Assert.Equal(["Books\nand paper", "Pens"], parsed.Transactions.Select(row => row.Description));
    }

    [Fact]
    public void An_rbc_row_with_a_trailing_empty_column_is_kept_and_parsed()
    {
        var (raw, parsed) = Import("Transaction Date,Description 1,CAD$,USD$\n2025-03-04,Books,-10,,");

        Assert.Equal(["2025-03-04,Books,-10,,"], raw.Records);
        Assert.Equal(-10m, Assert.Single(parsed.Transactions).Amount);
    }

    [Fact]
    public void The_tangerine_generic_layout_needs_its_hint_and_stores_the_format_name()
    {
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var content = "Date,Description,Amount\n2025-03-04,Books,-10";

        Assert.DoesNotContain(services.GetServices<IStatementReader>(), reader => reader.CanRead(new(content)));
        Assert.Equal("Tangerine", Import(content, "Tangerine").Raw.Format);
    }

    [Fact]
    public void Several_accounts_in_one_file_leave_the_statement_hint_empty_but_keep_each_row_hint()
    {
        var (_, parsed) = Import("Transaction Date,Description 1,Account Number,CAD$,USD$\n2025-03-04,A,ONE,-1,\n2025-03-05,B,TWO,-2,");

        Assert.Null(parsed.AccountHint);
        Assert.Equal(["ONE", "TWO"], parsed.Transactions.Select(row => row.AccountHint));
    }

    [Fact]
    public void Parsing_depends_only_on_the_raw_statement()
    {
        var raw = new RawStatement("Simplii", "Date,Transaction Details,Funds Out,Funds In", ["2025-03-04,Books,10,"]);
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var parser = services.GetServices<IStatementParser>().Single(item => item.Format == "Simplii");

        Assert.Equal(parser.Parse(raw).Transactions, parser.Parse(raw).Transactions);
    }

    [Fact]
    public void A_bad_record_names_its_position_and_never_quotes_its_text()
    {
        const string secret = "SECRET-ACCOUNT-TEXT";
        var raw = new RawStatement("Simplii", "Date,Transaction Details,Funds Out,Funds In", ["2025-03-04,Books,10,", $"{secret},Pens,not-a-number,"]);
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();

        var error = Assert.Throws<StatementRecordException>(() => services.GetServices<IStatementParser>().Single(item => item.Format == "Simplii").Parse(raw));

        Assert.Equal(1, error.RecordIndex);
        Assert.Null(error.InnerException);
        Assert.DoesNotContain(secret, error.ToString());
    }

    [Fact]
    public void A_parser_refuses_another_formats_statement()
    {
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();

        Assert.Throws<FormatException>(() => services.GetServices<IStatementParser>().Single(item => item.Format == "RBC")
            .Parse(new RawStatement("Simplii", "Date", ["2025-03-04"])));
    }
}
