using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Converts stored PayPal CSV records into transactions.
/// </summary>
public sealed class PayPalParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    /// <inheritdoc />
    public override string Format => "PayPal";
    protected override ParsedTransaction Convert(CsvReader row) => new(Dates.Parse(CsvText.Required(row, "Date")), Amounts.Parse(CsvText.Required(row, "Net")),
        CsvText.Required(row, "Currency"), CsvText.Field(row, "Name") ?? CsvText.Required(row, "Type"), CsvText.Required(row, "Transaction ID"));
}
