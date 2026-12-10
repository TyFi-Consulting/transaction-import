namespace TyFi.TransactionImport;

public sealed record ParsedTransaction(
    DateOnly Date,
    decimal Amount,
    string Currency,
    string Description,
    string? BankTransactionId,
    string? AccountHint = null);
