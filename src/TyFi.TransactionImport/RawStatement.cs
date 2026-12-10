namespace TyFi.TransactionImport;

/// <summary>
/// Stores the detected format, file-level context and ordered record text needed for replay.
/// </summary>
public sealed record RawStatement(string Format, string? Header, IReadOnlyList<string> Records);
