using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>A character that the books name, and the chapters that name it.</summary>
public sealed record NamedCharacter(CastName Cast, IReadOnlySet<ChapterRef> Chapters, Importance Importance);
