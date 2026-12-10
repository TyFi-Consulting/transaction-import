namespace TyFi.TransactionImport;

public sealed class FingerprintStep : IEnrichmentStep
{
    public IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context) =>
        batch.Select(draft => draft with
        {
            Fingerprint = new(context.Account, draft.Transaction.Amount,
            draft.Transaction.Description.Replace(" - ", " "), draft.Transaction.Date)
        }).ToArray();
}
