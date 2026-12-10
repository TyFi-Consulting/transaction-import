namespace TyFi.TransactionImport;

public sealed record Fingerprint(
    string Account,
    decimal Amount,
    string Description,
    DateOnly Date);
