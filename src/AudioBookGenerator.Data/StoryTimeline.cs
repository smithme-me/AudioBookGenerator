using System.Diagnostics.CodeAnalysis;

namespace AudioBookGenerator.Data;

/// <summary>What the user adds to the timeline of a project.</summary>
public sealed record StoryTimeline
{
    /// <summary>In the order of the user. A file from an older version can be without it.</summary>
    [AllowNull]
    public IReadOnlyList<StoryEvent> Events { get => field ?? []; init; }
}
