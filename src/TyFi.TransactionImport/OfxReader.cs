using System.Text.RegularExpressions;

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
        var records = Transaction.Matches(file.Content).Select(match => match.Value).ToArray();
        var header = Transaction.Replace(file.Content, "");
        if (header.Contains("<STMTTRN>", StringComparison.Ordinal))
        {
            throw new FormatException("Unexpected OFX transaction structure.");
        }
        return new("OFX", header, records);
    }
}
