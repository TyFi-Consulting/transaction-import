namespace TyFi.TransactionImport;

/// <summary>
/// Recognizes and separates PayPal CSV records.
/// </summary>
public sealed class PayPalReader : CsvStatementReader
{
    protected override string Format => "PayPal";
    protected override bool Accepts(string[] headers, bool hinted) => new[] { "Date", "Currency", "Net", "Transaction ID", "Name", "Type" }.All(headers.Contains);
}
