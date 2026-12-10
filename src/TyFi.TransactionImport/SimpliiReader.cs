namespace TyFi.TransactionImport;

/// <summary>
/// Recognizes and separates Simplii CSV records.
/// </summary>
public sealed class SimpliiReader : CsvStatementReader
{
    protected override string Format => "Simplii";
    protected override bool Accepts(string[] headers, bool hinted) => new[] { "Date", "Transaction Details", "Funds Out", "Funds In" }.All(headers.Contains);
}
