namespace TyFi.TransactionImport;

public sealed record StatementFile(string Content, string? FormatHint = null);
public sealed record StatementBalance(DateOnly Date, decimal Amount, string Currency);
public sealed record ParsedTransaction(DateOnly Date, decimal Amount, string Currency, string Description,
    string? BankTransactionId, string RawText, string? AccountHint = null);
public sealed record ParsedStatement(string? AccountHint, StatementBalance? ClosingBalance,
    IReadOnlyList<ParsedTransaction> Transactions);

public interface IStatementParser
{
    bool CanParse(StatementFile file);
    ParsedStatement Parse(StatementFile file);
}