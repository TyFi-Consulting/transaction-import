namespace TyFi.TransactionImport;

/// <summary>
/// Contains interpreted statement metadata and one transaction per raw record.
/// </summary>
/// <param name="AccountHint">Common account identifier, when the statement supplies one.</param>
/// <param name="ClosingBalance">Reported ledger balance, if present.</param>
/// <param name="Transactions">Parsed transactions in raw record order.</param>
/// <param name="Institution">Normalized name of the issuing institution, when the statement identifies one.</param>
public sealed record ParsedStatement(string? AccountHint, StatementBalance? ClosingBalance,
    IReadOnlyList<ParsedTransaction> Transactions, string? Institution = null);
