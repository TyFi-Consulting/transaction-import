using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TyFi.TransactionImport.Tests;

public class OfxTests
{
    private static string Leaf(bool sgml, string name, string value) => $"<{name}>{value}" + (sgml ? "" : $"</{name}>");

    private static (string Content, string Row) Sample(bool sgml)
    {
        var row = "<STMTTRN>" + Leaf(sgml, "TRNAMT", "-12.40") + Leaf(sgml, "DTPOSTED", "20250104120000[-5:EST]") + Leaf(sgml, "FITID", "TEST-ID") +
            Leaf(sgml, "NAME", sgml ? "Books & paper" : "Books &amp; paper") + "</STMTTRN>";
        var content = (sgml ? "OFXHEADER:100\nDATA:OFXSGML\n\n" : "<?xml version=\"1.0\"?>") + "<OFX><CCSTMTRS>" +
            Leaf(sgml, "CURDEF", "CAD") + "<CCACCTFROM>" + Leaf(sgml, "ACCTID", "TEST") + "</CCACCTFROM><BANKTRANLIST>" + row + "</BANKTRANLIST><LEDGERBAL>" +
            Leaf(sgml, "BALAMT", "90.00") + Leaf(sgml, "DTASOF", "20250105") + "</LEDGERBAL></CCSTMTRS></OFX>";

        return (content, row);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Keeps_each_transaction_block_as_written_and_parses_it_with_the_header(bool sgml)
    {
        var (content, row) = Sample(sgml);
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var file = new StatementFile(content);

        var raw = Assert.Single(services.GetServices<IStatementReader>(), reader => reader.CanRead(file)).Read(file);
        var parsed = Assert.Single(services.GetServices<IStatementParser>(), parser => parser.Format == raw.Format).Parse(raw);

        Assert.Equal("OFX", raw.Format);
        Assert.Equal([row], raw.Records);
        Assert.DoesNotContain("<STMTTRN>", raw.Header);
        Assert.Equal("TEST", parsed.AccountHint);
        Assert.Equal(new StatementBalance(new(2025, 1, 5), 90m, "CAD"), parsed.ClosingBalance);
        Assert.Equal(new ParsedTransaction(new(2025, 1, 4), -12.40m, "CAD", "Books & paper", "TEST-ID", "TEST"), Assert.Single(parsed.Transactions));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_institution_comes_from_the_sign_on_block_and_is_normalized(bool sgml)
    {
        var (content, _) = Sample(sgml);
        var signOn = "<SIGNONMSGSRSV1><SONRS><FI>" + Leaf(sgml, "ORG", " Example  Bank ") + Leaf(sgml, "FID", "1") + "</FI></SONRS></SIGNONMSGSRSV1>";
        var parser = new OfxParser(new AmountParser(), new StatementDateParser());

        var named = parser.Parse(new OfxReader().Read(new StatementFile(content.Replace("<OFX>", "<OFX>" + signOn))));
        var anonymous = parser.Parse(new OfxReader().Read(new StatementFile(content)));

        Assert.Equal("EXAMPLE BANK", named.Institution);
        Assert.Null(anonymous.Institution);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_organization_outside_the_sign_on_block_is_never_the_institution(bool sgml)
    {
        var (content, _) = Sample(sgml);
        var elsewhere = "<FI>" + Leaf(sgml, "ORG", "Unrelated") + "</FI>";
        var signOn = "<SIGNONMSGSRSV1><SONRS><FI>" + Leaf(sgml, "ORG", "Real Bank") + "</FI></SONRS></SIGNONMSGSRSV1>";
        var parser = new OfxParser(new AmountParser(), new StatementDateParser());

        var shadowed = parser.Parse(new OfxReader().Read(new StatementFile(content.Replace("<OFX>", "<OFX>" + elsewhere + signOn))));
        var absent = parser.Parse(new OfxReader().Read(new StatementFile(content.Replace("<OFX>", "<OFX>" + elsewhere))));

        Assert.Equal("REAL BANK", shadowed.Institution);
        Assert.Null(absent.Institution);
    }

    [Fact]
    public void A_parsed_statement_still_deconstructs_into_three_values()
    {
        var statement = new ParsedStatement("ACCOUNT", null, [], "BANK");

        var (account, balance, transactions) = statement;

        Assert.Equal(("ACCOUNT", null, 0), (account, balance, transactions.Count));
    }

    [Theory]
    [InlineData(true, "Books & paper", "Receipt 42", "Books & paper - Receipt 42")]
    [InlineData(false, "Books &amp; paper", "Receipt 42", "Books & paper - Receipt 42")]
    [InlineData(true, "Books", null, "Books")]
    [InlineData(true, null, "Receipt 42", "Receipt 42")]
    [InlineData(true, "  Books  ", "  Receipt 42  ", "Books - Receipt 42")]
    public void The_description_joins_the_name_and_memo_the_way_the_old_importer_did(bool sgml, string? name, string? memo, string expected)
    {
        var (content, row) = Sample(sgml);
        var written = "<STMTTRN>" + Leaf(sgml, "TRNAMT", "-1.00") + Leaf(sgml, "DTPOSTED", "20250104") +
            (name is null ? "" : Leaf(sgml, "NAME", name)) + (memo is null ? "" : Leaf(sgml, "MEMO", memo)) + "</STMTTRN>";
        var raw = new OfxReader().Read(new StatementFile(content.Replace(row, written)));

        var parsed = new OfxParser(new AmountParser(), new StatementDateParser()).Parse(raw);

        Assert.Equal(expected, Assert.Single(parsed.Transactions).Description);
    }

    [Fact]
    public void A_record_with_neither_name_nor_memo_reports_only_its_position()
    {
        var (content, row) = Sample(false);
        var bare = "<STMTTRN><TRNAMT>-1.00</TRNAMT><DTPOSTED>20250104</DTPOSTED></STMTTRN>";
        var raw = new OfxReader().Read(new StatementFile(content.Replace(row, bare)));

        var error = Assert.Throws<StatementRecordException>(() => new OfxParser(new AmountParser(), new StatementDateParser()).Parse(raw));

        Assert.Equal(0, error.RecordIndex);
    }

    [Fact]
    public void Stored_records_replay_with_their_inherited_xml_namespaces()
    {
        var (content, row) = Sample(false);
        var extended = row.Replace("</STMTTRN>", "<bank:metadata/><list:detail/></STMTTRN>");
        var file = content.Replace("<CCSTMTRS>", "<CCSTMTRS xmlns:bank=\"urn:bank\">")
            .Replace("<BANKTRANLIST>", "<BANKTRANLIST xmlns:list=\"urn:list\">")
            .Replace(row, extended);

        var raw = new OfxReader().Read(new StatementFile(file));
        var parser = new OfxParser(new AmountParser(), new StatementDateParser());

        Assert.Equal(extended, Assert.Single(raw.Records));
        Assert.Equal("TEST-ID", Assert.Single(parser.Parse(raw).Transactions).BankTransactionId);
        var invalid = raw with { Records = [extended, extended.Replace("bank:metadata", "undeclared:metadata")] };
        var error = Assert.Throws<StatementRecordException>(() => parser.Parse(invalid));
        Assert.Equal(1, error.RecordIndex);
        Assert.Null(error.InnerException);
    }

    [Fact]
    public void A_stored_statement_without_a_ledger_balance_has_no_closing_balance()
    {
        var (content, row) = Sample(false);
        var header = content.Replace(row, "");
        header = header[..header.IndexOf("<LEDGERBAL>", StringComparison.Ordinal)] + "</CCSTMTRS></OFX>";
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();

        var parsed = services.GetServices<IStatementParser>().Single(parser => parser.Format == "OFX").Parse(new RawStatement("OFX", header, [row]));

        Assert.Null(parsed.ClosingBalance);
        Assert.Single(parsed.Transactions);
    }

    [Fact]
    public void A_bad_record_names_its_position_and_never_quotes_its_text()
    {
        var (content, row) = Sample(false);
        var broken = row.Replace("-12.40", "SECRET-AMOUNT");
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var raw = Assert.Single(services.GetServices<IStatementReader>(), reader => reader.CanRead(new(content))).Read(new(content));

        var error = Assert.Throws<StatementRecordException>(() => services.GetServices<IStatementParser>().Single(parser => parser.Format == "OFX")
            .Parse(raw with { Records = [row, broken] }));

        Assert.Equal(1, error.RecordIndex);
        Assert.DoesNotContain("SECRET-AMOUNT", error.ToString());
    }

    [Fact]
    public void A_broken_header_does_not_quote_the_statement()
    {
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();

        var error = Assert.Throws<FormatException>(() => services.GetServices<IStatementParser>().Single(parser => parser.Format == "OFX")
            .Parse(new RawStatement("OFX", "<OFX><CCSTMTRS><CURDEF>SECRET-HEADER</OFX>", [])));

        Assert.Null(error.InnerException);
        Assert.DoesNotContain("SECRET-HEADER", error.ToString());
    }

    [Fact]
    public void The_reader_preserves_multiple_real_records_in_order_and_leaves_their_surroundings_intact()
    {
        var (content, first) = Sample(false);
        var second = first.Replace("TEST-ID", "SECOND-ID").Replace("<NAME>", "\r\n<NAME>");
        var separator = "\r\n<!-- between records -->\n";

        var raw = new OfxReader().Read(new StatementFile(content.Replace(first, first + separator + second)));

        Assert.Equal([first, second], raw.Records);
        Assert.Equal(content.Replace(first, separator), raw.Header);
    }

    [Fact]
    public void The_reader_rejects_transaction_blocks_outside_the_statement_list()
    {
        var (content, row) = Sample(false);
        var reader = new OfxReader();
        foreach (var unsupported in new[]
        {
            content.Replace(row, $"<!--{row}-->"),
            content.Replace(row, "") + row,
            content.Replace(row, "").Replace("</CCSTMTRS>", row + "</CCSTMTRS>"),
            content.Replace("</BANKTRANLIST>", "</BANKTRANLIST><BANKTRANLIST>" + row + "</BANKTRANLIST>"),
            content.Replace("<STMTTRN>", "<STMTTRN >")
        })
        {
            var error = Assert.Throws<FormatException>(() => reader.Read(new StatementFile(unsupported)));
            Assert.Null(error.InnerException);
            Assert.DoesNotContain("TEST-ID", error.Message);
        }
    }

    [Fact]
    public void A_file_with_stray_transaction_markup_is_rejected_by_the_reader()
    {
        var (content, _) = Sample(false);
        var stray = new StatementFile(content + "<STMTTRN>");
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();

        Assert.Throws<FormatException>(() => services.GetServices<IStatementReader>().Single(reader => reader.CanRead(stray)).Read(stray));
    }
}
