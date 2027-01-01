using System.Text;
using System.Xml.Linq;

namespace AudioBookGenerator.Data.Books;

/// <summary>The pages of an EPUB, in reading order.</summary>
internal static class EpubFile
{
    public static SourceText Read(byte[] content, string fallbackTitle)
    {
        using var zip = new ZipParts(content);
        XElement container = zip.LoadXml("META-INF/container.xml");
        string packagePath = Attribute(Named(container, "rootfile").FirstOrDefault(), "full-path");
        XElement package = zip.LoadXml(packagePath);

        var pages = Named(package, "item")
            .GroupBy(i => Attribute(i, "id"), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => Attribute(g.First(), "href"), StringComparer.Ordinal);

        var text = new StringBuilder();
        foreach (XElement reference in Named(package, "itemref"))
        {
            if (pages.TryGetValue(Attribute(reference, "idref"), out string? href))
            {
                string page = HtmlText.Convert(zip.ReadText(Resolve(packagePath, href)));
                text.Append(page).Append("\n\n");
            }
        }

        string title = Named(package, "title").FirstOrDefault()?.Value.Trim() ?? "";
        return new SourceText(title.Length > 0 ? title : fallbackTitle, text.ToString().Trim());
    }

    private static IEnumerable<XElement> Named(XElement root, string name) => root.Descendants().Where(e => e.Name.LocalName == name);

    private static string Attribute(XElement? element, string name) => element?.Attribute(name)?.Value ?? "";

    /// <summary>A link in the package is relative to the package file, and escaped as in a web address.</summary>
    private static string Resolve(string packagePath, string href)
    {
        var package = new Uri(new Uri("zip:///"), packagePath);
        return Uri.TryCreate(package, href, out Uri? page) ? Uri.UnescapeDataString(page.AbsolutePath).TrimStart('/') : "";
    }
}
