namespace TyFi.TransactionImport;

/// <summary>
/// A record could not be parsed. The message names its position and never includes its text.
/// </summary>
/// <param name="recordIndex">Zero-based position in the stored statement.</param>
public sealed class StatementRecordException(int recordIndex) : FormatException($"Record {recordIndex} could not be parsed.")
{
    /// <summary>
    /// Gets the zero-based index of the unreadable record.
    /// </summary>
    public int RecordIndex { get; } = recordIndex;
}
