namespace TyFi.TransactionImport;

/// <summary>
/// Projects the fields of an existing transaction needed for duplicate detection.
/// </summary>
/// <param name="Id">Identifier to reference when a draft matches this candidate.</param>
/// <param name="Upload">Upload that supplied the candidate.</param>
/// <param name="Fingerprint">Account-scoped comparison key.</param>
/// <param name="BankTransactionId">Original bank ID, when available.</param>
public sealed record StoredTransaction(
    string Id,
    string Upload,
    Fingerprint Fingerprint,
    string? BankTransactionId);
