using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Converts stored PayPal CSV records into transactions.
/// </summary>
/// <param name="amounts">Parses signed amounts from this format's numeric columns.</param>
/// <param name="dates">Parses the posting date from this format's date column.</param>
public sealed class PayPalParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    /// <inheritdoc />
    public override string Format => "PayPal";

    /// <inheritdoc />
    protected override ParsedTransaction Convert(CsvReader row) => new(Dates.Parse(CsvText.Required(row, "Date")), Amounts.Parse(CsvText.Required(row, "Net")),
        CsvText.Required(row, "Currency"), CsvText.Field(row, "Name") ?? CsvText.Required(row, "Type"), CsvText.Required(row, "Transaction ID"));
}
