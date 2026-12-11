using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Replays historical Canadian Mint export rows using the legacy importer's amount convention.
/// </summary>
/// <param name="amounts">Parses the exported amount before the legacy sign adjustment.</param>
/// <param name="dates">Parses the exported transaction date.</param>
public sealed class MintParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    /// <inheritdoc />
    public override string Format => "Mint";

    /// <inheritdoc />
    protected override string? Institution => null;

    /// <inheritdoc />
    protected override ParsedTransaction Convert(CsvReader row)
    {
        var account = CsvText.Required(row, "Account Name");
        var amount = Amounts.Parse(CsvText.Required(row, "Amount"));
        if (account == "chequing personal" && !string.IsNullOrEmpty(row.GetField(2)))
        {
            amount = -amount;
        }

        return new ParsedTransaction(Dates.Parse(CsvText.Required(row, "Date")), amount, "CAD",
            CsvText.Required(row, "Description"), null, account);
    }
}