namespace TyFi.TransactionImport;

public sealed record ParsedStatement(string? AccountHint, StatementBalance? ClosingBalance,
    IReadOnlyList<ParsedTransaction> Transactions);
