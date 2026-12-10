namespace TyFi.TransactionImport;

/// <summary>
/// Builds the account, amount, description and date key used for duplicate comparisons.
/// </summary>
public sealed class FingerprintStep : IEnrichmentStep
{
    /// <inheritdoc />
    public IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context) =>
        batch.Select(draft => draft with
        {
            Fingerprint = new(context.Account, draft.Transaction.Amount,
            draft.Transaction.Description.Replace(" - ", " "), draft.Transaction.Date)
        }).ToArray();
}
