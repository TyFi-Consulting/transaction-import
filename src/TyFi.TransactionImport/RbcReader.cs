namespace TyFi.TransactionImport;

/// <summary>
/// Recognizes and separates RBC CSV records.
/// </summary>
public sealed class RbcReader : CsvStatementReader
{
    /// <inheritdoc />
    protected override string Format => "RBC";

    /// <inheritdoc />
    protected override bool Accepts(string[] headers, bool hinted) => new[] { "Transaction Date", "Description 1", "CAD$", "USD$" }.All(headers.Contains);
}
