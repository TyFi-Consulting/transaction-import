using System.Globalization;

namespace TyFi.TransactionImport;

public sealed class StatementDateParser : IStatementDateParser
{
    public DateOnly Parse(string rawDate) => DateOnly.ParseExact(rawDate.Trim(),
        ["yyyyMMdd", "yyyy-MM-dd", "M/d/yyyy", "MM/dd/yyyy", "M/d/yy"], CultureInfo.InvariantCulture);
}
