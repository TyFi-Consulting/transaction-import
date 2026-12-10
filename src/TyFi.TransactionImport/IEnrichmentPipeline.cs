namespace TyFi.TransactionImport;

/// <summary>
/// Applies the registered enrichment steps in registration order.
/// </summary>
public interface IEnrichmentPipeline
{
    /// <summary>
    /// Enriches a batch using the caller's account and existing transactions.
    /// </summary>
    /// <param name="batch">Drafts in statement order.</param>
    /// <param name="context">Account and upload history for duplicate comparison.</param>
    /// <returns>Enriched drafts in input order.</returns>
    IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context);
}
