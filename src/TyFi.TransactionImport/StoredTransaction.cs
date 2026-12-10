namespace TyFi.TransactionImport;

public sealed record StoredTransaction(
    string Id,
    string Upload,
    Fingerprint Fingerprint,
    string? BankTransactionId);
