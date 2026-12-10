using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace TyFi.TransactionImport;

/// <summary>
/// Shares CSV record and field handling between format detection, storage and replay.
/// </summary>
internal static class CsvText
{
    /// <summary>
    /// Opens decoded text with BOM handling, trimmed header lookup and raw data excluded from parser diagnostics.
    /// </summary>
    internal static CsvReader Open(string content) => new(new StringReader(content.TrimStart('\uFEFF')), new CsvConfiguration(CultureInfo.InvariantCulture)
    {
        PrepareHeaderForMatch = args => args.Header.Trim(),
        ExceptionMessagesContainRawData = false
    });

    /// <summary>
    /// Removes trailing record terminators while retaining quoted newlines inside the record.
    /// </summary>
    internal static string Record(CsvReader row) => row.Parser.RawRecord.TrimEnd('\r', '\n');

    /// <summary>
    /// Reads a trimmed field by column name, treating missing or blank values as absent.
    /// </summary>
    internal static string? Field(CsvReader row, string name) => row.TryGetField<string>(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <summary>
    /// Requires a nonblank field without including its contents in an error.
    /// </summary>
    internal static string Required(CsvReader row, string name) => Field(row, name) ?? throw new FormatException("Missing column value.");
}
