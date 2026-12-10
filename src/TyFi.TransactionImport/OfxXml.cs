using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace TyFi.TransactionImport;

/// <summary>
/// Converts OFX fragments to XML elements, closing SGML leaf tags when needed.
/// </summary>
internal static class OfxXml
{
    /// <summary>
    /// Reconstructs namespace bindings in scope at a transaction's parent, applying nearer declarations last.
    /// </summary>
    internal static XmlParserContext RecordContext(XElement parent)
    {
        var names = new NameTable();
        var namespaces = new XmlNamespaceManager(names);
        foreach (var declaration in parent.AncestorsAndSelf().Reverse().Attributes().Where(attribute => attribute.IsNamespaceDeclaration))
        {
            namespaces.AddNamespace(declaration.Name.LocalName == "xmlns" ? "" : declaration.Name.LocalName, declaration.Value);
        }

        return new XmlParserContext(names, namespaces, null, XmlSpace.None);
    }

    /// <summary>
    /// Reads an SGML or XML fragment starting at the given element. SGML is detected from the statement's own header.
    /// </summary>
    internal static XElement Parse(
        string text,
        string root,
        bool? sgml = null,
        XmlParserContext? context = null)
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
        using var input = new StringReader(xml);
        using var reader = XmlReader.Create(input, new XmlReaderSettings { IgnoreWhitespace = true }, context);
        return XElement.Load(reader);
    }
}
