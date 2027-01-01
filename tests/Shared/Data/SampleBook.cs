using AudioBookGenerator.Data;

namespace AudioBookGenerator.Tests;

internal static class SampleBook
{
    /// <summary>Two chapters; Malin is in the first one only.</summary>
    public static string Text => $"Chapter 1\n\n{FakeLanguageModel.Quote}. So Malin left.\n\n{Words(150)}\n\nChapter 2\n\n{Words(200)}";

    public static IReadOnlyList<ChapterText> Chapters { get; } =
        [new("Chapter 1", FakeLanguageModel.Quote + "."), new("Chapter 2", "The road was empty.")];

    public static string Words(int count) => string.Join(' ', Enumerable.Repeat("word", count));

    public static Character Character(string name, params (CharacterField Field, string Text)[] fields) =>
        Data.Character.Named(name) with { Id = name, Fields = fields.ToDictionary(f => f.Field, f => f.Text) };

    public static ChapterRef Chapter(string title) => new("Stone Lantern", title);
}
