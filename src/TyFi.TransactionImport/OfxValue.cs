using System.Xml.Linq;

namespace TyFi.TransactionImport;

/// <summary>
/// Extracts leaf values from OFX elements after XML or SGML decoding.
/// </summary>
internal static class OfxValue
{
    /// <summary>
    /// Returns a trimmed child value or null for a missing or blank element.
    /// </summary>
    internal static string? Optional(XElement element, string tag) => element.Element(tag)?.Value.Trim() is { Length: > 0 } value ? value : null;

    /// <summary>
    /// Requires a nonblank child value and reports only the tag name on failure.
    /// </summary>
    internal static string Required(XElement element, string tag) => Optional(element, tag) ?? throw new FormatException($"Missing OFX {tag}.");

    /// <summary>
    /// Extracts the eight-character calendar date prefix from an OFX date or timestamp.
    /// </summary>
    internal static string Date(XElement element, string tag) => Required(element, tag) is { Length: >= 8 } value ? value[..8] : throw new FormatException($"Invalid OFX {tag}.");

    /// <summary>
    /// Joins a transaction's name and memo as "NAME - MEMO", uses whichever one is present alone, and requires at least one.
    /// </summary>
    internal static string Description(XElement transaction) => (Optional(transaction, "NAME"), Optional(transaction, "MEMO")) switch
    {
        (null, null) => throw new FormatException("Missing OFX NAME and MEMO."),
        (var name, null) => name!,
        (null, var memo) => memo,
        var (name, memo) => $"{name} - {memo}"
    };

    /// <summary>
    /// Reads the institution name from SIGNONMSGSRSV1/SONRS/FI/ORG only, upper-cased with whitespace collapsed, or null when absent.
    /// </summary>
    internal static string? Institution(XElement document) => document.Element("SIGNONMSGSRSV1")?.Element("SONRS")?.Element("FI")?.Element("ORG")?.Value
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } words ? string.Join(' ', words).ToUpperInvariant() : null;
}
