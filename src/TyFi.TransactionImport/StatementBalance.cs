namespace TyFi.TransactionImport;

public sealed record StatementBalance(DateOnly Date, decimal Amount, string Currency);
