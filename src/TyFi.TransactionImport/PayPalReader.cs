namespace TyFi.TransactionImport;

/// <summary>
/// Recognizes and separates PayPal CSV records.
/// </summary>
public sealed class PayPalReader : CsvStatementReader
{
    /// <inheritdoc />
    protected override string Format => "PayPal";

    /// <inheritdoc />
    protected override bool Accepts(string[] headers, bool hinted) => new[] { "Date", "Currency", "Net", "Transaction ID", "Name", "Type" }.All(headers.Contains);
}
