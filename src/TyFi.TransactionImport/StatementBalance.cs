namespace TyFi.TransactionImport;

/// <summary>
/// Represents a ledger balance reported by the institution, not a sum of the imported rows.
/// </summary>
/// <param name="Date">Date as of which the balance applies.</param>
/// <param name="Amount">Signed ledger balance.</param>
/// <param name="Currency">Currency of the balance.</param>
public sealed record StatementBalance(DateOnly Date, decimal Amount, string Currency);
