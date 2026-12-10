using System.Globalization;

namespace TyFi.TransactionImport;

/// <summary>
/// Parses signed decimal amounts using invariant number separators.
/// </summary>
public sealed class AmountParser : IAmountParser
{
    /// <inheritdoc />
    public decimal Parse(string rawAmount) => decimal.Parse(rawAmount, NumberStyles.Number, CultureInfo.InvariantCulture);
}
