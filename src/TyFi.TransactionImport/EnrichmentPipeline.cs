namespace TyFi.TransactionImport;

/// <summary>
/// Passes each step's output to the next step without changing the import context.
/// </summary>
/// <param name="steps">Enrichment steps in execution order.</param>
public sealed class EnrichmentPipeline(IEnumerable<IEnrichmentStep> steps) : IEnrichmentPipeline
{
    private readonly IEnumerable<IEnrichmentStep> _steps = steps ?? throw new ArgumentNullException(nameof(steps));

    /// <inheritdoc />
    public IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context) =>
        _steps.Aggregate(batch, (current, step) => step.Apply(current, context));
}
