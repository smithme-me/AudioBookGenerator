using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace AudioBookGenerator.Data.Books;

/// <summary>The text parts of a zipped book. It reads the zip in memory and writes no file.</summary>
internal sealed class ZipParts(byte[] content) : IDisposable
{
    private readonly ZipArchive _zip = new(new MemoryStream(content), ZipArchiveMode.Read);
    private long _budget = BookReader.LargestText;

    public void Dispose() => _zip.Dispose();

    public string ReadText(string path)
    {
        ZipArchiveEntry entry = _zip.GetEntry(path) ?? throw new InvalidDataException($"the part \"{path}\" is missing");
        _budget -= entry.Length;
        if (_budget < 0)
        {
            throw new InvalidDataException("it is too large");
        }

        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    public XmlReader OpenXml(string path)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        return XmlReader.Create(new StringReader(ReadText(path)), settings);
    }

    public XElement LoadXml(string path)
    {
        using XmlReader reader = OpenXml(path);
        return XElement.Load(reader);
    }
}
