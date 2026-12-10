namespace TyFi.TransactionImport;

/// <summary>
/// Represents the financial fields interpreted from a single source record, before enrichment.
/// </summary>
/// <param name="Date">Transaction posting date.</param>
/// <param name="Amount">Signed amount in the transaction currency.</param>
/// <param name="Currency">Currency code reported or implied by the format.</param>
/// <param name="Description">Description extracted from the source record.</param>
/// <param name="BankTransactionId">Institution-provided transaction identifier, when available.</param>
/// <param name="AccountHint">Source account identifier, when available; not an authorized account selection.</param>
public sealed record ParsedTransaction(
    DateOnly Date,
    decimal Amount,
    string Currency,
    string Description,
    string? BankTransactionId,
    string? AccountHint = null);
