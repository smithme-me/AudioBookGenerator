using System.Buffers.Binary;
using System.Text;

namespace AudioBookGenerator.Data.Books;

/// <summary>
/// The text of a MOBI file: a Palm database, in which the first record describes the book and the next ones have its HTML in
/// pieces of 4 KB.
/// </summary>
internal static class MobiFile
{
    private const int CountAt = 76;
    private const int ListAt = 78;
    private const int BytesOfAnEntry = 8;
    private const int LongHeader = 0xE4;
    private const int NotCompressed = 1;
    private const int Compressed = 2;
    private const int NewestFormat = 8;

    public static SourceText Read(byte[] content, string fallbackTitle)
    {
        if (content.Length < ListAt || !content.AsSpan(60, 8).SequenceEqual("BOOKMOBI"u8))
        {
            throw new InvalidDataException("it is not a MOBI file");
        }

        ReadOnlySpan<byte> header = Record(content, 0);
        int compression = Short(header, 0);
        if (Short(header, 12) != 0)
        {
            throw new InvalidDataException("it has a copy protection");
        }

        if (compression is not (NotCompressed or Compressed) || Number(header, 36) >= NewestFormat)
        {
            throw new InvalidDataException("the app does not know this kind of MOBI. Convert it to EPUB first");
        }

        Encoding encoding = Number(header, 28) == Encoding.UTF8.CodePage ? Encoding.UTF8 : BookReader.Windows;
        int marks = Number(header, 20) >= LongHeader ? Short(header, 242) : 0;
        using var html = new MemoryStream();
        for (int i = 1; i <= Short(header, 8); i++)
        {
            ReadOnlySpan<byte> piece = WithoutMarks(Record(content, i), marks);
            if (compression == Compressed)
            {
                PalmText.Expand(piece, html);
            }
            else
            {
                html.Write(piece);
            }

            if (html.Length > BookReader.LargestText)
            {
                throw new InvalidDataException("it is too large");
            }
        }

        string title = encoding.GetString(Slice(header, Number(header, 84), Number(header, 88))).Trim();
        string text = HtmlText.Convert(encoding.GetString(html.GetBuffer(), 0, (int)html.Length));
        return new SourceText(title.Length > 0 ? title : fallbackTitle, text);
    }

    private static ReadOnlySpan<byte> Record(ReadOnlySpan<byte> content, int index)
    {
        int count = Short(content, CountAt);
        int start = Number(content, ListAt + (index * BytesOfAnEntry));
        int end = index + 1 < count ? Number(content, ListAt + ((index + 1) * BytesOfAnEntry)) : content.Length;
        return index < count ? Slice(content, start, end - start) : throw Damaged();
    }

    /// <summary>A record can end with marks for a reader app, one kind for each bit. The lowest bit is a cut letter.</summary>
    private static ReadOnlySpan<byte> WithoutMarks(ReadOnlySpan<byte> record, int marks)
    {
        for (int kinds = marks >> 1; kinds != 0; kinds >>= 1)
        {
            if ((kinds & 1) != 0)
            {
                record = Slice(record, 0, record.Length - SizeOfMark(record));
            }
        }

        bool hasCutLetter = (marks & 1) != 0 && record.Length > 0;
        return hasCutLetter ? Slice(record, 0, record.Length - (record[^1] & 3) - 1) : record;
    }

    /// <summary>The size is at the end, in groups of 7 bits. The first group has the high bit.</summary>
    private static int SizeOfMark(ReadOnlySpan<byte> record)
    {
        int size = 0;
        foreach (byte part in record[Math.Max(0, record.Length - 4)..])
        {
            size = (part & 0x80) != 0 ? part & 0x7F : (size << 7) | part;
        }

        return size;
    }

    private static int Short(ReadOnlySpan<byte> bytes, int at) => BinaryPrimitives.ReadUInt16BigEndian(Slice(bytes, at, 2));

    private static int Number(ReadOnlySpan<byte> bytes, int at) => BinaryPrimitives.ReadInt32BigEndian(Slice(bytes, at, 4));

    private static ReadOnlySpan<byte> Slice(ReadOnlySpan<byte> bytes, int start, int length)
    {
        bool isInside = start >= 0 && length >= 0 && start <= bytes.Length - length;
        return isInside ? bytes.Slice(start, length) : throw Damaged();
    }

    private static InvalidDataException Damaged() => new("it is damaged");
}
