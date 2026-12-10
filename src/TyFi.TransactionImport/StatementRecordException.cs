namespace TyFi.TransactionImport;

/// <summary>
/// A record could not be parsed. The message names its position and never includes its text.
/// </summary>
public sealed class StatementRecordException(int recordIndex) : FormatException($"Record {recordIndex} could not be parsed.")
{
    /// <summary>
    /// Gets the zero-based index of the unreadable record.
    /// </summary>
    public int RecordIndex { get; } = recordIndex;
}
