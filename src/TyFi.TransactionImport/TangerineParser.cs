using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Converts stored Tangerine CSV records into transactions.
/// </summary>
public sealed class TangerineParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    /// <inheritdoc />
    public override string Format => "Tangerine";
    protected override ParsedTransaction Convert(CsvReader row) => new(Dates.Parse(CsvText.Required(row, "Date")), Amounts.Parse(CsvText.Required(row, "Amount")),
        "CAD", CsvText.Field(row, "Name") ?? CsvText.Required(row, "Description"), null);
}
