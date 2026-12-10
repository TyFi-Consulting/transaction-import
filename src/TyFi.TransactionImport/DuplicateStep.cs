namespace TyFi.TransactionImport;

/// <summary>
/// Marks matches within the same account, preferring bank IDs and otherwise comparing
/// fingerprints across uploads when the account's bank-ID policy permits it.
/// </summary>
public sealed class DuplicateStep : IEnrichmentStep
{
    /// <inheritdoc />
    public IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context)
    {
        var stored = context.Existing.Where(row => row.Fingerprint.Account == context.Account).ToArray();
        var byId = stored.Where(row => !string.IsNullOrWhiteSpace(row.BankTransactionId)).ToLookup(row => row.BankTransactionId);
        var byFingerprint = stored.ToLookup(row => row.Fingerprint);
        return batch.Select(draft =>
        {
            var fingerprint = draft.Fingerprint ?? throw new InvalidOperationException("Fingerprint step must run first.");
            var bankId = draft.Transaction.BankTransactionId;
            var match = byId[bankId].FirstOrDefault() ?? byFingerprint[fingerprint].FirstOrDefault(row =>
                row.Upload != context.Upload && (!context.TrustBankIds || string.IsNullOrWhiteSpace(bankId) ||
                    string.IsNullOrWhiteSpace(row.BankTransactionId)));
            return draft with { DuplicateOf = match?.Id };
        }).ToArray();
    }
}
