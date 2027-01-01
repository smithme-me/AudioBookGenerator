namespace AudioBookGenerator.Core.Books;

internal static class Prose
{
    public static string[] Words(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    public static int CountWords(string text) => Words(text).Length;
}
