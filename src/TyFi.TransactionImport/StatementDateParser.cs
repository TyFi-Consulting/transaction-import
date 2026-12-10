using System.Globalization;

namespace TyFi.TransactionImport;

/// <summary>
/// Matches statement dates against the supported numeric date formats in invariant culture.
/// </summary>
public sealed class StatementDateParser : IStatementDateParser
{
    /// <inheritdoc />
    public DateOnly Parse(string rawDate) => DateOnly.ParseExact(rawDate.Trim(),
        ["yyyyMMdd", "yyyy-MM-dd", "M/d/yyyy", "MM/dd/yyyy", "M/d/yy"], CultureInfo.InvariantCulture);
}
