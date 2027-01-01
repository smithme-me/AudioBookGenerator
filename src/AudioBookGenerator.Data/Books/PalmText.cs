namespace AudioBookGenerator.Data.Books;

/// <summary>The PalmDOC compression, which repeats text from the last 2 KB.</summary>
internal static class PalmText
{
    private const int LongestRun = 8;

    /// <summary>Each record is compressed for itself, so a repeat never goes back into the record before it.</summary>
    public static void Expand(ReadOnlySpan<byte> record, Stream target)
    {
        var text = new List<byte>(record.Length * 2);
        int at = 0;
        while (at < record.Length)
        {
            byte code = record[at++];
            if (code is >= 1 and <= LongestRun)
            {
                int end = Math.Min(at + code, record.Length);
                text.AddRange(record[at..end]);
                at = end;
            }
            else if (code < 0x80)
            {
                text.Add(code);
            }
            else if (code >= 0xC0)
            {
                text.Add((byte)' ');
                text.Add((byte)(code ^ 0x80));
            }
            else if (at < record.Length)
            {
                int pair = ((code << 8) | record[at++]) & 0x3FFF;
                Repeat(text, pair >> 3, (pair & 7) + 3);
            }
        }

        target.Write([.. text]);
    }

    private static void Repeat(List<byte> text, int distance, int length)
    {
        if (distance == 0 || distance > text.Count)
        {
            throw new InvalidDataException("it is damaged");
        }

        for (int i = 0; i < length; i++)
        {
            text.Add(text[^distance]);
        }
    }
}
