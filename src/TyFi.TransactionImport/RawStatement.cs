namespace TyFi.TransactionImport;

/// <summary>
/// Stores the detected format, file-level context and ordered record text needed for replay.
/// </summary>
/// <param name="Format">Stable identifier used to select the replay parser.</param>
/// <param name="Header">Format-specific header or statement context outside the records.</param>
/// <param name="Records">Source records in order; one CSV record may span several text lines.</param>
public sealed record RawStatement(string Format, string? Header, IReadOnlyList<string> Records);
