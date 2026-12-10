namespace TyFi.TransactionImport;

public sealed record TransactionDraft(
    ParsedTransaction Transaction,
    Fingerprint? Fingerprint = null,
    string? DuplicateOf = null,
    IReadOnlyList<string>? Suggestions = null);
