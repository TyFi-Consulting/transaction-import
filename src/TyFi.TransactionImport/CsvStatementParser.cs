using CsvHelper;

namespace TyFi.TransactionImport;

/// <summary>
/// Parses stored CSV records. Depends only on the raw statement, never on a file name or the clock.
/// </summary>
/// <param name="amounts">Parses numeric fields under the shared statement conventions.</param>
/// <param name="dates">Interprets posting dates without locale-dependent conversions.</param>
public abstract class CsvStatementParser(IAmountParser amounts, IStatementDateParser dates) : IStatementParser
{
    /// <inheritdoc />
    public abstract string Format { get; }

    /// <summary>
    /// Gets the institution reported for every statement of this format, or null when rows do not identify one.
    /// </summary>
    protected virtual string? Institution => Format;

    /// <summary>
    /// Maps the current CSV record to the financial fields defined by this format.
    /// </summary>
    /// <param name="row">Reader positioned on a record with a validated column count.</param>
    /// <returns>The transaction for that record.</returns>
    protected abstract ParsedTransaction Convert(CsvReader row);

    /// <summary>
    /// Gets the amount parser shared by the format-specific column mappings.
    /// </summary>
    protected IAmountParser Amounts { get; } = amounts ?? throw new ArgumentNullException(nameof(amounts));

    /// <summary>
    /// Gets the date parser shared by the format-specific column mappings.
    /// </summary>
    protected IStatementDateParser Dates { get; } = dates ?? throw new ArgumentNullException(nameof(dates));

    /// <inheritdoc />
    public ParsedStatement Parse(RawStatement statement)
    {
        if (statement.Format != Format || statement.Header is null)
        {
            throw new FormatException($"Not a {Format} statement.");
        }
        var rows = new List<ParsedTransaction>();
        try
        {
            using var reader = CsvText.Open(statement.Header + "\n" + string.Join("\n", statement.Records));
            reader.Read();
            reader.ReadHeader();
            foreach (var record in statement.Records)
            {
                try
                {
                    if (!reader.Read() || CsvText.Record(reader) != record)
                    {
                        throw new StatementRecordException(rows.Count);
                    }

                    var extraEmpty = Format == "RBC" && reader.Parser.Count == reader.HeaderRecord!.Length + 1 && reader.Parser.Record![^1] == "";
                    if (reader.Parser.Count != reader.HeaderRecord!.Length && !extraEmpty)
                    {
                        throw new FormatException();
                    }
                    rows.Add(Convert(reader));
                }
                catch (Exception error) when (error is FormatException or OverflowException or ArgumentException or CsvHelperException)
                {
                    // No inner exception: its message would quote the record.
                    throw new StatementRecordException(rows.Count);
                }
            }
        }
        catch (CsvHelperException)
        {
            throw new FormatException("The CSV structure could not be read.");
        }
        var accounts = rows.Select(row => row.AccountHint).Distinct().Take(2).ToArray();
        return new(accounts.Length == 1 ? accounts[0] : null, null, rows, Institution);
    }
}
