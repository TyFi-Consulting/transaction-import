using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Replays historical Canadian Mint export rows, taking each amount's sign from its transaction type.
/// </summary>
/// <param name="amounts">Parses the exported amount, which Mint writes as a positive number.</param>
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
        var amount = Math.Abs(Amounts.Parse(CsvText.Required(row, "Amount")));
        amount = CsvText.Required(row, "Transaction Type").ToLowerInvariant() switch
        {
            "debit" => -amount,
            "credit" => amount,
            _ => throw new FormatException("Unknown Mint transaction type.")
        };

        return new ParsedTransaction(Dates.Parse(CsvText.Required(row, "Date")), amount, "CAD",
            CsvText.Required(row, "Description"), null, account);
    }
}