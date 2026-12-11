namespace TyFi.TransactionImport;

/// <summary>
/// Recognizes and separates Tangerine CSV records.
/// </summary>
public sealed class TangerineReader : CsvStatementReader
{
    /// <inheritdoc />
    protected override string Format => "Tangerine";

    /// <inheritdoc />
    protected override bool Accepts(string[] headers, bool hinted) => new[] { "Date", "Amount" }.All(headers.Contains) &&
        (headers.Contains("Name") && headers.Contains("Transaction") || hinted && headers.Contains("Description") &&
            !new[] { "Original Description", "Transaction Type", "Account Name" }.All(headers.Contains));
}
