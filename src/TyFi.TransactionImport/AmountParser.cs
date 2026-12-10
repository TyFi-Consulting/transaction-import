using System.Globalization;

namespace TyFi.TransactionImport;

public sealed class AmountParser : IAmountParser
{
    public decimal Parse(string rawAmount) => decimal.Parse(rawAmount, NumberStyles.Number, CultureInfo.InvariantCulture);
}
