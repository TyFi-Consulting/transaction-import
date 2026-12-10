using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TyFi.TransactionImport;

/// <summary>
/// Converts OFX fragments to XML elements, closing SGML leaf tags when needed.
/// </summary>
internal static class OfxXml
{
    /// <summary>
    /// Reads an SGML or XML fragment starting at the given element. SGML is detected from the statement's own header.
    /// </summary>
    internal static XElement Parse(string text, string root, bool? sgml = null)
    {
        var isSgml = sgml ?? text.AsSpan().TrimStart().StartsWith("OFXHEADER:");
        var start = text.IndexOf($"<{root}>", StringComparison.Ordinal);
        if (start < 0)
        {
            throw new FormatException("Missing OFX element.");
        }
        var xml = text[start..];
        if (isSgml)
        {
            var source = xml;
            xml = Regex.Replace(source, @"<([A-Z][A-Z0-9_.]*)>([^<]*)(?=<)", match =>
            {
                var name = match.Groups[1].Value;
                var value = match.Groups[2].Value;
                if (string.IsNullOrWhiteSpace(value) || source.AsSpan(match.Index + match.Length).StartsWith($"</{name}>"))
                {
                    return match.Value;
                }
                return $"<{name}>{Regex.Replace(value, @"&(?!amp;|lt;|gt;|quot;|apos;|#\d+;|#x[0-9a-fA-F]+;)", "&amp;")}</{name}>";
            });
        }
        return XElement.Parse(xml);
    }
}
