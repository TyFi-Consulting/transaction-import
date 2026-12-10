namespace TyFi.TransactionImport;

public interface IEnrichmentStep
{
    IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context);
}
