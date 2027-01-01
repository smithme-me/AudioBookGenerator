namespace AudioBookGenerator.Data;

/// <summary>Who says what in a chapter. The id is of the text that it was made from, so a corrected chapter has no script.</summary>
public sealed record ChapterScript(string TextId, IReadOnlyList<ScriptLine> Lines);
