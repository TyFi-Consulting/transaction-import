namespace TyFi.TransactionImport;

/// <summary>
/// Supplies decoded statement text to a reader without requiring file-system access.
/// </summary>
/// <param name="Content">Complete decoded file contents.</param>
/// <param name="FormatHint">Optional format selection used to narrow reader detection.</param>
public sealed record StatementFile(string Content, string? FormatHint = null);
