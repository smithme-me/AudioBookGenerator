using System.Buffers;

namespace AudioBookGenerator.Data.Library;

/// <summary>Names that the user typed, or that come from a book, as names of files and folders on each OS.</summary>
internal static class FileNames
{
    private const int LongestName = 80;

    // The set of Windows, which is the strictest: a library can move to another computer.
    private static readonly SearchValues<char> s_refused = SearchValues.Create("<>:\"/\\|?*");

    private static readonly HashSet<string> s_devices = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    public static string Safe(string text)
    {
        char[] letters = [.. text.Select(c => char.IsControl(c) || s_refused.Contains(c) ? ' ' : c)];
        string name = string.Join(' ', new string(letters).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        name = (name.Length > LongestName ? name[..LongestName] : name).Trim(' ', '.');
        if (name.Length == 0)
        {
            return "Untitled";
        }

        return s_devices.Contains(name.Split('.')[0]) ? name + "_" : name;
    }

    /// <summary>The name, or the name with a number when the folder already has it.</summary>
    public static string Unused(string folder, string text)
    {
        string name = Safe(text);
        string unused = name;
        int number = 1;
        while (Path.Exists(Path.Combine(folder, unused)))
        {
            number++;
            unused = $"{name} ({number})";
        }

        return unused;
    }

    /// <summary>True for a name that <see cref="Unused"/> can give for the text.</summary>
    public static bool IsFor(string name, string text)
    {
        string safe = Safe(text);
        bool isNumbered = name.StartsWith(safe + " (", StringComparison.OrdinalIgnoreCase) && name.EndsWith(')');
        return isNumbered || name.Equals(safe, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A name that is one part of a path, so that it cannot leave its folder.</summary>
    public static string Check(string name)
    {
        bool valid = name.Length > 0 && name.Trim('.').Length > 0 && name.AsSpan().IndexOfAny(s_refused) < 0;
        return valid ? name : throw new DataException($"\"{name}\" cannot be the name of a folder.", innerException: null);
    }
}
