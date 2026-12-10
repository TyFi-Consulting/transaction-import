namespace TyFi.TransactionImport;

/// <summary>
/// Carries a parsed transaction and the information accumulated by enrichment steps.
/// </summary>
/// <param name="Transaction">Original parsed financial fields.</param>
/// <param name="Fingerprint">Comparison key, once computed.</param>
/// <param name="DuplicateOf">Identifier of a matching stored transaction, if found.</param>
/// <param name="Suggestions">Optional suggestions supplied by enrichment steps.</param>
public sealed record TransactionDraft(
    ParsedTransaction Transaction,
    Fingerprint? Fingerprint = null,
    string? DuplicateOf = null,
    IReadOnlyList<string>? Suggestions = null);
