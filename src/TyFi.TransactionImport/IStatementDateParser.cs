namespace TyFi.TransactionImport;

/// <summary>
/// Interprets calendar dates from supported statement formats.
/// </summary>
public interface IStatementDateParser
{
	/// <summary>
	/// Reads a date without applying a time zone conversion.
	/// </summary>
	/// <param name="rawDate">The date field extracted from the statement.</param>
	/// <returns>The calendar date recorded by the institution.</returns>
	DateOnly Parse(string rawDate);
}
