using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Converts stored Tangerine CSV records into transactions.
/// </summary>
/// <param name="amounts">Parses signed amounts from this format's numeric columns.</param>
/// <param name="dates">Parses the posting date from this format's date column.</param>
public sealed class TangerineParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    /// <inheritdoc />
    public override string Format => "Tangerine";

    /// <inheritdoc />
    protected override ParsedTransaction Convert(CsvReader row) => new(Dates.Parse(CsvText.Required(row, "Date")), Amounts.Parse(CsvText.Required(row, "Amount")),
        "CAD", CsvText.Field(row, "Name") ?? CsvText.Required(row, "Description"), null);
}
