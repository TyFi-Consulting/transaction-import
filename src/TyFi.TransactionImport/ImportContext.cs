namespace TyFi.TransactionImport;

/// <summary>
/// Supplies account-specific history and matching policy for one enrichment batch.
/// </summary>
/// <param name="Account">Identity of the account being imported.</param>
/// <param name="Upload">Identity of the current upload for cross-upload comparisons.</param>
/// <param name="TrustBankIds">Whether distinct nonempty bank IDs rule out a fingerprint match.</param>
/// <param name="Existing">Previously stored candidates to compare against the batch.</param>
public sealed record ImportContext(
    string Account,
    string Upload,
    bool TrustBankIds,
    IReadOnlyList<StoredTransaction> Existing);
