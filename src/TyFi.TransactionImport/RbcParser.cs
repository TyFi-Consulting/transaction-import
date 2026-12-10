using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Converts stored RBC CSV records into transactions.
/// </summary>
/// <param name="amounts">Parses signed amounts from this format's numeric columns.</param>
/// <param name="dates">Parses the posting date from this format's date column.</param>
public sealed class RbcParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    /// <inheritdoc />
    public override string Format => "RBC";

    /// <inheritdoc />
    protected override ParsedTransaction Convert(CsvReader row)
    {
        var cad = CsvText.Field(row, "CAD$");
        var usd = CsvText.Field(row, "USD$");
        if ((cad is null) == (usd is null))
        {
            throw new FormatException("Expected exactly one RBC currency amount.");
        }
        return new(Dates.Parse(CsvText.Required(row, "Transaction Date")), Amounts.Parse((cad ?? usd)!), cad is null ? "USD" : "CAD",
            CsvText.Required(row, "Description 1"), null, CsvText.Field(row, "Account Number"));
    }
}
