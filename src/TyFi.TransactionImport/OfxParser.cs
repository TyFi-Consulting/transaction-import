using System.Xml;

namespace TyFi.TransactionImport;

/// <summary>
/// Parses stored OFX records. Depends only on the raw statement.
/// </summary>
/// <param name="amounts">Parses transaction amounts and the ledger balance.</param>
/// <param name="dates">Parses the calendar portion of OFX timestamps.</param>
public sealed class OfxParser(IAmountParser amounts, IStatementDateParser dates) : IStatementParser
{
    private readonly IAmountParser _amounts = amounts ?? throw new ArgumentNullException(nameof(amounts));
    private readonly IStatementDateParser _dates = dates ?? throw new ArgumentNullException(nameof(dates));

    /// <inheritdoc />
    public string Format => "OFX";

    /// <inheritdoc />
    public ParsedStatement Parse(RawStatement statement)
    {
        if (statement.Format != Format || statement.Header is null)
        {
            throw new FormatException("Not an OFX statement.");
        }
        string? account;
        string currency;
        StatementBalance? balance;
        XmlParserContext context;
        string? institution;
        var sgml = statement.Header.AsSpan().TrimStart().StartsWith("OFXHEADER:");
        try
        {
            var document = OfxXml.Parse(statement.Header, "OFX");
            institution = OfxValue.Institution(document);
            var statements = document.Descendants().Where(node => node.Name == "STMTRS" || node.Name == "CCSTMTRS").ToArray();
            if (statements.Length != 1)
            {
                throw new FormatException("Expected one bank or credit card statement per file.");
            }
            var lists = statements[0].Elements("BANKTRANLIST").ToArray();
            if (lists.Length > 1)
            {
                throw new FormatException("Ambiguous OFX transaction list.");
            }

            context = OfxXml.RecordContext(lists.FirstOrDefault() ?? statements[0]);
            currency = OfxValue.Required(statements[0], "CURDEF");
            account = statements[0].Descendants("ACCTID").FirstOrDefault()?.Value.Trim();
            var ledger = statements[0].Element("LEDGERBAL");
            balance = ledger is null ? null : new StatementBalance(_dates.Parse(OfxValue.Date(ledger, "DTASOF")),
                _amounts.Parse(OfxValue.Required(ledger, "BALAMT")), currency);
        }
        catch (Exception error) when (error is FormatException or OverflowException or XmlException)
        {
            // No inner exception: XML and number errors can quote the statement text.
            throw new FormatException("The statement header could not be parsed.");
        }
        var transactions = new List<ParsedTransaction>();
        foreach (var record in statement.Records)
        {
            try
            {
                var node = OfxXml.Parse(record, "STMTTRN", sgml, context);
                transactions.Add(new(_dates.Parse(OfxValue.Date(node, "DTPOSTED")), _amounts.Parse(OfxValue.Required(node, "TRNAMT")), currency,
                    OfxValue.Optional(node, "NAME") ?? OfxValue.Required(node, "MEMO"), OfxValue.Optional(node, "FITID"), account));
            }
            catch (Exception error) when (error is FormatException or OverflowException or XmlException)
            {
                throw new StatementRecordException(transactions.Count);
            }
        }
        return new(account, balance, transactions, institution);
    }
}
