using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TyFi.TransactionImport;

public sealed class OfxParser(IAmountParser amounts, IStatementDateParser dates) : IStatementParser
{
    public bool CanParse(StatementFile file) => (file.FormatHint is null || file.FormatHint.Equals("OFX", StringComparison.OrdinalIgnoreCase) ||
        file.FormatHint.Equals("ASO", StringComparison.OrdinalIgnoreCase)) &&
        Regex.IsMatch(file.Content, @"^\s*(?:OFXHEADER:\d+|(?:<\?[^?]*\?>\s*)*<OFX>)", RegexOptions.CultureInvariant);

    public ParsedStatement Parse(StatementFile file)
    {
        if (!CanParse(file)) throw new FormatException("Unrecognized OFX payload.");
        var rootStart = file.Content.IndexOf("<OFX>", StringComparison.Ordinal);
        if (rootStart < 0) throw new FormatException("Missing OFX root.");
        var payload = file.Content[rootStart..];
        var xml = payload;
        if (file.Content.AsSpan().TrimStart().StartsWith("OFXHEADER:"))
        {
            xml = Regex.Replace(xml, @"<([A-Z][A-Z0-9_.]*)>([^<]*)(?=<)", match =>
            {
                var name = match.Groups[1].Value;
                var value = match.Groups[2].Value;
                if (string.IsNullOrWhiteSpace(value) || xml.AsSpan(match.Index + match.Length).StartsWith($"</{name}>")) return match.Value;
                return $"<{name}>{Regex.Replace(value, @"&(?!amp;|lt;|gt;|quot;|apos;|#\d+;|#x[0-9a-fA-F]+;)", "&amp;")}</{name}>";
            });
        }
        var root = XElement.Parse(xml);
        var statements = root.Descendants().Where(node => node.Name == "STMTRS" || node.Name == "CCSTMTRS").ToArray();
        if (statements.Length != 1) throw new FormatException("Expected one bank or credit card statement per file.");
        var statement = statements[0];
        var currency = OfxValue.Required(statement, "CURDEF");
        var account = statement.Descendants("ACCTID").FirstOrDefault()?.Value.Trim();
        var ledger = statement.Element("LEDGERBAL");
        var balance = ledger is null ? null : new StatementBalance(dates.Parse(OfxValue.Date(ledger, "DTASOF")),
            amounts.Parse(OfxValue.Required(ledger, "BALAMT")), currency);
        var records = Regex.Matches(payload, @"<STMTTRN>[\s\S]*?</STMTTRN>");
        var nodes = statement.Element("BANKTRANLIST")?.Elements("STMTTRN").ToArray() ?? [];
        if (nodes.Length != records.Count) throw new FormatException("Unexpected OFX transaction structure.");
        var transactions = nodes.Select((node, index) => new ParsedTransaction(dates.Parse(OfxValue.Date(node, "DTPOSTED")),
            amounts.Parse(OfxValue.Required(node, "TRNAMT")), currency, OfxValue.Optional(node, "NAME") ?? OfxValue.Required(node, "MEMO"),
            OfxValue.Optional(node, "FITID"), records[index].Value, account)).ToArray();
        return new(account, balance, transactions);
    }
}

internal static class OfxValue
{
    internal static string? Optional(XElement element, string tag) => element.Element(tag)?.Value.Trim() is { Length: > 0 } value ? value : null;
    internal static string Required(XElement element, string tag) => Optional(element, tag) ?? throw new FormatException($"Missing OFX {tag}.");
    internal static string Date(XElement element, string tag) => Required(element, tag) is { Length: >= 8 } value ? value[..8] : throw new FormatException($"Invalid OFX {tag}.");
}