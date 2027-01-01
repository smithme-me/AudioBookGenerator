using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>A question about a part of the book. Its notes are saved under the id, so that no part is read twice.</summary>
internal sealed record ReadingStep(
    Book Book, AnalysisStage Stage, string Subject, string NotesId, Func<CancellationToken, Task<PassageNotes>> Ask)
{
    /// <summary>True to read the part again when its notes are from an older version, which did not ask what happens.</summary>
    public bool NeedsScene { get; init; }
}
