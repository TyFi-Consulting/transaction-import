using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace TyFi.TransactionImport;

internal static class CsvText
{
    internal static CsvReader Open(string content) => new(new StringReader(content.TrimStart('\uFEFF')), new CsvConfiguration(CultureInfo.InvariantCulture)
    {
        PrepareHeaderForMatch = args => args.Header.Trim(),
        ExceptionMessagesContainRawData = false
    });

    internal static string Record(CsvReader row) => row.Parser.RawRecord.TrimEnd('\r', '\n');
    internal static string? Field(CsvReader row, string name) => row.TryGetField<string>(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
    internal static string Required(CsvReader row, string name) => Field(row, name) ?? throw new FormatException("Missing column value.");
}
