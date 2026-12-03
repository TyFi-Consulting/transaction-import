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

public abstract class CsvStatementParser(IAmountParser amounts, IStatementDateParser dates) : IStatementParser
{
    protected abstract string Format { get; }
    protected abstract bool Accepts(string[] headers, bool hinted);
    protected abstract ParsedTransaction Convert(CsvReader row);
    protected IAmountParser Amounts => amounts;
    protected IStatementDateParser Dates => dates;
    protected static string Raw(CsvReader row) => row.Parser.RawRecord.TrimEnd('\r', '\n');
    protected static string? Field(CsvReader row, string name) => row.TryGetField<string>(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
    protected static string Required(CsvReader row, string name) => Field(row, name) ?? throw new FormatException($"Missing {name} on record {row.Parser.Row}.");
    protected static CsvReader Open(StatementFile file) => new(new StringReader(file.Content.TrimStart('\uFEFF')), new CsvConfiguration(CultureInfo.InvariantCulture)
    {
        PrepareHeaderForMatch = args => args.Header.Trim(), ExceptionMessagesContainRawData = false
    });

    public bool CanParse(StatementFile file)
    {
        if (file.FormatHint is not null && !string.Equals(file.FormatHint, Format, StringComparison.OrdinalIgnoreCase)) return false;
        using var reader = Open(file);
        try
        {
            return reader.Read() && reader.ReadHeader() && Accepts(reader.HeaderRecord!.Select(header => header.Trim()).ToArray(), file.FormatHint is not null);
        }
        catch (BadDataException)
        {
            return false;
        }
    }

    public ParsedStatement Parse(StatementFile file)
    {
        if (!CanParse(file)) throw new FormatException($"Not a supported {Format} statement.");
        using var reader = Open(file);
        reader.Read();
        reader.ReadHeader();
        var rows = new List<ParsedTransaction>();
        while (reader.Read())
        {
            var extraEmpty = Format == "RBC" && reader.Parser.Count == reader.HeaderRecord!.Length + 1 && reader.Parser.Record![^1] == "";
            if (reader.Parser.Count != reader.HeaderRecord!.Length && !extraEmpty) throw new FormatException($"Unexpected column count on record {reader.Parser.Row}.");
            rows.Add(Convert(reader));
        }
        var accounts = rows.Select(row => row.AccountHint).Distinct().Take(2).ToArray();
        return new(accounts.Length == 1 ? accounts[0] : null, null, rows);
    }
}

public sealed class RbcParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    protected override string Format => "RBC";
    protected override bool Accepts(string[] headers, bool hinted) => new[] {"Transaction Date", "Description 1", "CAD$", "USD$"}.All(headers.Contains);
    protected override ParsedTransaction Convert(CsvReader row)
    {
        var cad = Field(row, "CAD$");
        var usd = Field(row, "USD$");
        if ((cad is null) == (usd is null)) throw new FormatException("Expected exactly one RBC currency amount.");
        return new(Dates.Parse(Required(row, "Transaction Date")), Amounts.Parse((cad ?? usd)!), cad is null ? "USD" : "CAD",
            Required(row, "Description 1"), null, Raw(row), Field(row, "Account Number"));
    }
}

public sealed class SimpliiParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    protected override string Format => "Simplii";
    protected override bool Accepts(string[] headers, bool hinted) => new[] {"Date", "Transaction Details", "Funds Out", "Funds In"}.All(headers.Contains);
    protected override ParsedTransaction Convert(CsvReader row)
    {
        var debit = Field(row, "Funds Out");
        var credit = Field(row, "Funds In");
        if ((debit is null) == (credit is null)) throw new FormatException("Expected exactly one Simplii debit or credit.");
        return new(Dates.Parse(Required(row, "Date")), debit is null ? Amounts.Parse(credit!) : -Math.Abs(Amounts.Parse(debit)),
            "CAD", Required(row, "Transaction Details"), null, Raw(row));
    }
}

public sealed class TangerineParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    protected override string Format => "Tangerine";
    protected override bool Accepts(string[] headers, bool hinted) => new[] {"Date", "Amount"}.All(headers.Contains) &&
        (headers.Contains("Name") && headers.Contains("Transaction") || hinted && headers.Contains("Description"));
    protected override ParsedTransaction Convert(CsvReader row) => new(Dates.Parse(Required(row, "Date")), Amounts.Parse(Required(row, "Amount")),
        "CAD", Field(row, "Name") ?? Required(row, "Description"), null, Raw(row));
}

public sealed class PayPalParser(IAmountParser amounts, IStatementDateParser dates) : CsvStatementParser(amounts, dates)
{
    protected override string Format => "PayPal";
    protected override bool Accepts(string[] headers, bool hinted) => new[] {"Date", "Currency", "Net", "Transaction ID", "Name", "Type"}.All(headers.Contains);
    protected override ParsedTransaction Convert(CsvReader row) => new(Dates.Parse(Required(row, "Date")), Amounts.Parse(Required(row, "Net")),
        Required(row, "Currency"), Field(row, "Name") ?? Required(row, "Type"), Required(row, "Transaction ID"), Raw(row));
}