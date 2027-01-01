using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>Everything that the read passages say about one character.</summary>
public sealed record CastMember(string Name, IReadOnlyList<string> Aliases, IReadOnlyList<Fact> Facts, IReadOnlyList<ChapterRef> Chapters)
{
    public IReadOnlyList<Scene> Scenes { get; init; } = [];
}
