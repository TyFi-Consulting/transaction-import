namespace TyFi.TransactionImport;

public sealed record ImportContext(
    string Account,
    string Upload,
    bool TrustBankIds,
    IReadOnlyList<StoredTransaction> Existing);
