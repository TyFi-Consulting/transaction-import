using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Converts stored Simplii CSV records into transactions.
/// </summary>
/// <param name="amounts">Parses signed amounts from this format's numeric columns.</param>
/// <param name="dates">Parses the posting date from this format's date column.</param>
public sealed class SimpliiParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    /// <inheritdoc />
    public override string Format => "Simplii";

    /// <inheritdoc />
    protected override ParsedTransaction Convert(CsvReader row)
    {
        var debit = CsvText.Field(row, "Funds Out");
        var credit = CsvText.Field(row, "Funds In");
        if ((debit is null) == (credit is null))
        {
            throw new FormatException("Expected exactly one Simplii debit or credit.");
        }
        return new(Dates.Parse(CsvText.Required(row, "Date")), debit is null ? Amounts.Parse(credit!) : -Math.Abs(Amounts.Parse(debit)),
            "CAD", CsvText.Required(row, "Transaction Details"), null);
    }
}
