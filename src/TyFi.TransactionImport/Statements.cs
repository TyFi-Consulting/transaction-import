namespace TyFi.TransactionImport;

public sealed record StatementFile(string Content, string? FormatHint = null);
public sealed record StatementBalance(DateOnly Date, decimal Amount, string Currency);
public sealed record RawStatement(string Format, string? Header, IReadOnlyList<string> Records);
public sealed record ParsedTransaction(DateOnly Date, decimal Amount, string Currency, string Description,
    string? BankTransactionId, string? AccountHint = null);
public sealed record ParsedStatement(string? AccountHint, StatementBalance? ClosingBalance,
    IReadOnlyList<ParsedTransaction> Transactions);

public interface IStatementReader
{
    bool CanRead(StatementFile file);
    RawStatement Read(StatementFile file);
}

public interface IStatementParser
{
    string Format { get; }
    ParsedStatement Parse(RawStatement statement);
}

/// <summary>A record could not be parsed. The message names its position and never includes its text.</summary>
public sealed class StatementRecordException(int recordIndex) : FormatException($"Record {recordIndex} could not be parsed.")
{
    public int RecordIndex { get; } = recordIndex;
}
