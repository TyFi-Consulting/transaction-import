using System.Xml.Linq;

namespace TyFi.TransactionImport;

internal static class OfxValue
{
    internal static string? Optional(XElement element, string tag) => element.Element(tag)?.Value.Trim() is { Length: > 0 } value ? value : null;
    internal static string Required(XElement element, string tag) => Optional(element, tag) ?? throw new FormatException($"Missing OFX {tag}.");
    internal static string Date(XElement element, string tag) => Required(element, tag) is { Length: >= 8 } value ? value[..8] : throw new FormatException($"Invalid OFX {tag}.");
}
