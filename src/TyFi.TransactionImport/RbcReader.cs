namespace TyFi.TransactionImport;

/// <summary>
/// Recognizes and separates Rbc CSV records.
/// </summary>
public sealed class RbcReader : CsvStatementReader
{
    protected override string Format => "RBC";
    protected override bool Accepts(string[] headers, bool hinted) => new[] { "Transaction Date", "Description 1", "CAD$", "USD$" }.All(headers.Contains);
}
