namespace TyFi.TransactionImport;

/// <summary>
/// Interprets an amount without relying on the importing machine's locale.
/// </summary>
public interface IAmountParser
{
	/// <summary>
	/// Converts the statement's numeric field to a decimal amount.
	/// </summary>
	/// <param name="rawAmount">The numeric field as supplied by the format parser.</param>
	/// <returns>The amount with its original sign.</returns>
	decimal Parse(string rawAmount);
}
