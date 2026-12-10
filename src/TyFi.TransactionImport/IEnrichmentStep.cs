namespace TyFi.TransactionImport;

/// <summary>
/// Adds one layer of derived information to a batch of parsed transactions.
/// </summary>
public interface IEnrichmentStep
{
    /// <summary>
    /// Transforms the drafts supplied by the preceding pipeline stage.
    /// </summary>
    /// <param name="batch">Drafts in statement order.</param>
    /// <param name="context">Account, upload, and transaction history used for comparisons.</param>
    /// <returns>The enriched drafts in the same order.</returns>
    IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context);
}
