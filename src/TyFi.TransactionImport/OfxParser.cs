using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace TyFi.TransactionImport;

/// <summary>Splits OFX or ASO into its transaction blocks, kept as written, and the rest of the statement.</summary>
public sealed class OfxReader : IStatementReader
{
    internal static readonly Regex Transaction = new(@"<STMTTRN>[\s\S]*?</STMTTRN>", RegexOptions.CultureInvariant);

    public bool CanRead(StatementFile file) => (file.FormatHint is null || file.FormatHint.Equals("OFX", StringComparison.OrdinalIgnoreCase) ||
        file.FormatHint.Equals("ASO", StringComparison.OrdinalIgnoreCase)) &&
        Regex.IsMatch(file.Content, @"^\s*(?:OFXHEADER:\d+|(?:<\?[^?]*\?>\s*)*<OFX>)", RegexOptions.CultureInvariant);

    public RawStatement Read(StatementFile file)
    {
        if (!CanRead(file)) throw new FormatException("Unrecognized OFX payload.");
        var records = Transaction.Matches(file.Content).Select(match => match.Value).ToArray();
        var header = Transaction.Replace(file.Content, "");
        if (header.Contains("<STMTTRN>", StringComparison.Ordinal)) throw new FormatException("Unexpected OFX transaction structure.");
        return new("OFX", header, records);
    }
}

/// <summary>Parses stored OFX records. Depends only on the raw statement.</summary>
public sealed class OfxParser(IAmountParser amounts, IStatementDateParser dates) : IStatementParser
{
    public string Format => "OFX";

    public ParsedStatement Parse(RawStatement statement)
    {
        if (statement.Format != Format || statement.Header is null) throw new FormatException("Not an OFX statement.");
        string? account;
        string currency;
        StatementBalance? balance;
        try
        {
            var statements = OfxXml.Parse(statement.Header, "OFX").Descendants().Where(node => node.Name == "STMTRS" || node.Name == "CCSTMTRS").ToArray();
            if (statements.Length != 1) throw new FormatException("Expected one bank or credit card statement per file.");
            currency = OfxValue.Required(statements[0], "CURDEF");
            account = statements[0].Descendants("ACCTID").FirstOrDefault()?.Value.Trim();
            var ledger = statements[0].Element("LEDGERBAL");
            balance = ledger is null ? null : new StatementBalance(dates.Parse(OfxValue.Date(ledger, "DTASOF")),
                amounts.Parse(OfxValue.Required(ledger, "BALAMT")), currency);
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
                var node = OfxXml.Parse(record, "STMTTRN", sgml: statement.Header.TrimStart().StartsWith("OFXHEADER:", StringComparison.Ordinal));
                transactions.Add(new(dates.Parse(OfxValue.Date(node, "DTPOSTED")), amounts.Parse(OfxValue.Required(node, "TRNAMT")), currency,
                    OfxValue.Optional(node, "NAME") ?? OfxValue.Required(node, "MEMO"), OfxValue.Optional(node, "FITID"), account));
            }
            catch (Exception error) when (error is FormatException or OverflowException or XmlException)
            {
                throw new StatementRecordException(transactions.Count);
            }
        }
        return new(account, balance, transactions);
    }
}

internal static class OfxXml
{
    /// <summary>Reads an SGML or XML fragment starting at the given element. SGML is detected from the statement's own header.</summary>
    internal static XElement Parse(string text, string root, bool? sgml = null)
    {
        var isSgml = sgml ?? text.AsSpan().TrimStart().StartsWith("OFXHEADER:");
        var start = text.IndexOf($"<{root}>", StringComparison.Ordinal);
        if (start < 0) throw new FormatException("Missing OFX element.");
        var xml = text[start..];
        if (isSgml)
        {
            var source = xml;
            xml = Regex.Replace(source, @"<([A-Z][A-Z0-9_.]*)>([^<]*)(?=<)", match =>
            {
                var name = match.Groups[1].Value;
                var value = match.Groups[2].Value;
                if (string.IsNullOrWhiteSpace(value) || source.AsSpan(match.Index + match.Length).StartsWith($"</{name}>")) return match.Value;
                return $"<{name}>{Regex.Replace(value, @"&(?!amp;|lt;|gt;|quot;|apos;|#\d+;|#x[0-9a-fA-F]+;)", "&amp;")}</{name}>";
            });
        }
        return XElement.Parse(xml);
    }
}

internal static class OfxValue
{
    internal static string? Optional(XElement element, string tag) => element.Element(tag)?.Value.Trim() is { Length: > 0 } value ? value : null;
    internal static string Required(XElement element, string tag) => Optional(element, tag) ?? throw new FormatException($"Missing OFX {tag}.");
    internal static string Date(XElement element, string tag) => Required(element, tag) is { Length: >= 8 } value ? value[..8] : throw new FormatException($"Invalid OFX {tag}.");
}
