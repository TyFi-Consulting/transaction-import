using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Splits a CSV file into its header record and one entry per CSV record, as written.
/// </summary>
public abstract class CsvStatementReader : IStatementReader
{
    protected abstract string Format { get; }
    protected abstract bool Accepts(string[] headers, bool hinted);

    /// <inheritdoc />
    public bool CanRead(StatementFile file)
    {
        if (file.FormatHint is not null && !string.Equals(file.FormatHint, Format, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        using var reader = CsvText.Open(file.Content);
        try
        {
            return reader.Read() && reader.ReadHeader() && Accepts(reader.HeaderRecord!.Select(header => header.Trim()).ToArray(), file.FormatHint is not null);
        }
        catch (CsvHelperException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public RawStatement Read(StatementFile file)
    {
        if (!CanRead(file))
        {
            throw new FormatException($"Not a supported {Format} statement.");
        }
        try
        {
            using var reader = CsvText.Open(file.Content);
            reader.Read();
            reader.ReadHeader();
            var header = CsvText.Record(reader);
            var records = new List<string>();
            while (reader.Read())
            {
                records.Add(CsvText.Record(reader));
            }
            return new(Format, header, records);
        }
        catch (CsvHelperException)
        {
            throw new FormatException("The CSV structure could not be read.");
        }
    }
}
