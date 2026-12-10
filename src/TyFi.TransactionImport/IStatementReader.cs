namespace TyFi.TransactionImport;

/// <summary>
/// Recognizes and separates a decoded statement without interpreting its transactions.
/// </summary>
public interface IStatementReader
{
    /// <summary>
    /// Checks the content and optional format hint.
    /// </summary>
    /// <param name="file">Decoded statement supplied by the caller.</param>
    /// <returns>True when this reader recognizes the format.</returns>
    bool CanRead(StatementFile file);

    /// <summary>
    /// Extracts the context and ordered source records.
    /// </summary>
    /// <param name="file">A statement recognized by this reader.</param>
    /// <returns>The raw input to persist for deterministic replay.</returns>
    RawStatement Read(StatementFile file);
}
