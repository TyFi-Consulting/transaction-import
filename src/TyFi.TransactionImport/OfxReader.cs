using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace TyFi.TransactionImport;

/// <summary>
/// Splits OFX or ASO into its transaction blocks, kept as written, and the rest of the statement.
/// </summary>
public sealed class OfxReader : IStatementReader
{
    /// <summary>
    /// Matches a whole transaction block, including its original markup and line endings.
    /// </summary>
    internal static readonly Regex Transaction = new(@"<STMTTRN>[\s\S]*?</STMTTRN>", RegexOptions.CultureInvariant);

    /// <inheritdoc />
    public bool CanRead(StatementFile file) => (file.FormatHint is null || file.FormatHint.Equals("OFX", StringComparison.OrdinalIgnoreCase) ||
        file.FormatHint.Equals("ASO", StringComparison.OrdinalIgnoreCase)) &&
        Regex.IsMatch(file.Content, @"^\s*(?:OFXHEADER:\d+|(?:<\?[^?]*\?>\s*)*<OFX>)", RegexOptions.CultureInvariant);

    /// <inheritdoc />
    public RawStatement Read(StatementFile file)
    {
        if (!CanRead(file))
        {
            throw new FormatException("Unrecognized OFX payload.");
        }
        try
        {
            var document = OfxXml.Parse(file.Content, "OFX");
            var statements = document.Descendants().Where(node => node.Name == "STMTRS" || node.Name == "CCSTMTRS").ToArray();
            var transactions = document.Descendants().Where(node => node.Name.LocalName == "STMTTRN").ToArray();
            var records = Transaction.Matches(file.Content).Select(match => match.Value).ToArray();
            if (statements.Length != 1 || statements[0].Elements("BANKTRANLIST").Skip(1).Any() ||
                transactions.Length != records.Length || transactions.Any(node => node.Name != "STMTTRN" ||
                node.Parent?.Name != "BANKTRANLIST" || node.Parent.Parent != statements[0]))
            {
                throw new FormatException("Unexpected OFX transaction structure.");
            }

            const string marker = "TyFiRecordBoundary";
            foreach (var transaction in transactions)
            {
                transaction.ReplaceWith(new XElement(marker));
            }

            var markedText = Transaction.Replace(file.Content, $"<{marker}/>");
            if (!XNode.DeepEquals(document, OfxXml.Parse(markedText, "OFX")))
            {
                throw new FormatException("Unexpected OFX transaction boundaries.");
            }

            return new("OFX", Transaction.Replace(file.Content, ""), records);
        }
        catch (XmlException)
        {
            throw new FormatException("Unexpected OFX transaction structure.");
        }
    }
}
