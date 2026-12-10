using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Splits a CSV file into its header record and one entry per CSV record, as written.
/// </summary>
public abstract class CsvStatementReader : IStatementReader
{
    /// <summary>
    /// Gets the stable format name written to the raw statement.
    /// </summary>
    protected abstract string Format { get; }

    /// <summary>
    /// Recognizes the column layout, taking an explicit format hint into account.
    /// </summary>
    /// <param name="headers">Trimmed column names from the header record.</param>
    /// <param name="hinted">Whether the caller explicitly selected this reader's format.</param>
    /// <returns>True when the header is supported by this format.</returns>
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
