namespace TyFi.TransactionImport;

/// <summary>
/// Interprets records produced by a reader for a stable format.
/// </summary>
public interface IStatementParser
{
    /// <summary>
    /// Gets the stable format identifier stored with uploads.
    /// </summary>
    string Format { get; }

    /// <summary>
    /// Parses one transaction per stored record, in the original order.
    /// </summary>
    /// <param name="statement">Stored header and records for this format.</param>
    /// <returns>Statement metadata and positionally aligned transactions.</returns>
    ParsedStatement Parse(RawStatement statement);
}
