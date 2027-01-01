namespace AudioBookGenerator.Data;

/// <summary>What one passage of the book says about one character.</summary>
public sealed record Sighting(string Name, IReadOnlyList<string> Aliases, ChapterRef Chapter, IReadOnlyList<Fact> Facts)
{
    /// <summary>Null when the model was not asked for it: in notes of an older version, and in passages about all characters.</summary>
    public Scene? Scene { get; init; }
}
