namespace TyFi.TransactionImport;

/// <summary>
/// Identifies a possible repeat transaction when a bank ID is absent or not trusted.
/// </summary>
/// <param name="Account">Caller-assigned account identity, not a display name.</param>
/// <param name="Amount">Signed transaction amount.</param>
/// <param name="Description">Description normalized for comparison.</param>
/// <param name="Date">Posting date.</param>
public sealed record Fingerprint(
    string Account,
    decimal Amount,
    string Description,
    DateOnly Date);
