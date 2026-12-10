using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace TyFi.TransactionImport;

public interface IAmountParser { decimal Parse(string rawAmount); }
public interface IStatementDateParser { DateOnly Parse(string rawDate); }
public sealed class AmountParser : IAmountParser
{
    public decimal Parse(string rawAmount) => decimal.Parse(rawAmount, NumberStyles.Number, CultureInfo.InvariantCulture);
}
public sealed class StatementDateParser : IStatementDateParser
{
    public DateOnly Parse(string rawDate) => DateOnly.ParseExact(rawDate.Trim(),
        ["yyyyMMdd", "yyyy-MM-dd", "M/d/yyyy", "MM/dd/yyyy", "M/d/yy"], CultureInfo.InvariantCulture);
}

internal static class CsvText
{
    internal static CsvReader Open(string content) => new(new StringReader(content.TrimStart('\uFEFF')), new CsvConfiguration(CultureInfo.InvariantCulture)
    {
        PrepareHeaderForMatch = args => args.Header.Trim(), ExceptionMessagesContainRawData = false
    });

    internal static string Record(CsvReader row) => row.Parser.RawRecord.TrimEnd('\r', '\n');
    internal static string? Field(CsvReader row, string name) => row.TryGetField<string>(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
    internal static string Required(CsvReader row, string name) => Field(row, name) ?? throw new FormatException("Missing column value.");
}

/// <summary>Splits a CSV file into its header record and one entry per CSV record, as written.</summary>
public abstract class CsvStatementReader : IStatementReader
{
    protected abstract string Format { get; }
    protected abstract bool Accepts(string[] headers, bool hinted);

    public bool CanRead(StatementFile file)
    {
        if (file.FormatHint is not null && !string.Equals(file.FormatHint, Format, StringComparison.OrdinalIgnoreCase)) return false;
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

    public RawStatement Read(StatementFile file)
    {
        if (!CanRead(file)) throw new FormatException($"Not a supported {Format} statement.");
        try
        {
            using var reader = CsvText.Open(file.Content);
            reader.Read();
            reader.ReadHeader();
            var header = CsvText.Record(reader);
            var records = new List<string>();
            while (reader.Read()) records.Add(CsvText.Record(reader));
            return new(Format, header, records);
        }
        catch (CsvHelperException)
        {
            throw new FormatException("The CSV structure could not be read.");
        }
    }
}

public sealed class RbcReader : CsvStatementReader
{
    protected override string Format => "RBC";
    protected override bool Accepts(string[] headers, bool hinted) => new[] {"Transaction Date", "Description 1", "CAD$", "USD$"}.All(headers.Contains);
}

public sealed class SimpliiReader : CsvStatementReader
{
    protected override string Format => "Simplii";
    protected override bool Accepts(string[] headers, bool hinted) => new[] {"Date", "Transaction Details", "Funds Out", "Funds In"}.All(headers.Contains);
}

public sealed class TangerineReader : CsvStatementReader
{
    protected override string Format => "Tangerine";
    protected override bool Accepts(string[] headers, bool hinted) => new[] {"Date", "Amount"}.All(headers.Contains) &&
        (headers.Contains("Name") && headers.Contains("Transaction") || hinted && headers.Contains("Description"));
}

public sealed class PayPalReader : CsvStatementReader
{
    protected override string Format => "PayPal";
    protected override bool Accepts(string[] headers, bool hinted) => new[] {"Date", "Currency", "Net", "Transaction ID", "Name", "Type"}.All(headers.Contains);
}

/// <summary>Parses stored CSV records. Depends only on the raw statement, never on a file name or the clock.</summary>
public abstract class CsvStatementParser(IAmountParser amounts, IStatementDateParser dates) : IStatementParser
{
    public abstract string Format { get; }
    protected abstract ParsedTransaction Convert(CsvReader row);
    protected IAmountParser Amounts => amounts;
    protected IStatementDateParser Dates => dates;

    public ParsedStatement Parse(RawStatement statement)
    {
        if (statement.Format != Format || statement.Header is null) throw new FormatException($"Not a {Format} statement.");
        var rows = new List<ParsedTransaction>();
        try
        {
            using var reader = CsvText.Open(statement.Header + "\n" + string.Join("\n", statement.Records));
            reader.Read();
            reader.ReadHeader();
            while (reader.Read())
            {
                try
                {
                    var extraEmpty = Format == "RBC" && reader.Parser.Count == reader.HeaderRecord!.Length + 1 && reader.Parser.Record![^1] == "";
                    if (reader.Parser.Count != reader.HeaderRecord!.Length && !extraEmpty) throw new FormatException();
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
        if (rows.Count != statement.Records.Count) throw new FormatException("The records do not match the statement.");
        var accounts = rows.Select(row => row.AccountHint).Distinct().Take(2).ToArray();
        return new(accounts.Length == 1 ? accounts[0] : null, null, rows);
    }
}

public sealed class RbcParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    public override string Format => "RBC";
    protected override ParsedTransaction Convert(CsvReader row)
    {
        var cad = CsvText.Field(row, "CAD$");
        var usd = CsvText.Field(row, "USD$");
        if ((cad is null) == (usd is null)) throw new FormatException("Expected exactly one RBC currency amount.");
        return new(Dates.Parse(CsvText.Required(row, "Transaction Date")), Amounts.Parse((cad ?? usd)!), cad is null ? "USD" : "CAD",
            CsvText.Required(row, "Description 1"), null, CsvText.Field(row, "Account Number"));
    }
}

public sealed class SimpliiParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    public override string Format => "Simplii";
    protected override ParsedTransaction Convert(CsvReader row)
    {
        var debit = CsvText.Field(row, "Funds Out");
        var credit = CsvText.Field(row, "Funds In");
        if ((debit is null) == (credit is null)) throw new FormatException("Expected exactly one Simplii debit or credit.");
        return new(Dates.Parse(CsvText.Required(row, "Date")), debit is null ? Amounts.Parse(credit!) : -Math.Abs(Amounts.Parse(debit)),
            "CAD", CsvText.Required(row, "Transaction Details"), null);
    }
}

public sealed class TangerineParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    public override string Format => "Tangerine";
    protected override ParsedTransaction Convert(CsvReader row) => new(Dates.Parse(CsvText.Required(row, "Date")), Amounts.Parse(CsvText.Required(row, "Amount")),
        "CAD", CsvText.Field(row, "Name") ?? CsvText.Required(row, "Description"), null);
}

public sealed class PayPalParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    public override string Format => "PayPal";
    protected override ParsedTransaction Convert(CsvReader row) => new(Dates.Parse(CsvText.Required(row, "Date")), Amounts.Parse(CsvText.Required(row, "Net")),
        CsvText.Required(row, "Currency"), CsvText.Field(row, "Name") ?? CsvText.Required(row, "Type"), CsvText.Required(row, "Transaction ID"));
}
