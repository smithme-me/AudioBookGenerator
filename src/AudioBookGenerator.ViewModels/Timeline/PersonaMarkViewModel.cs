using AudioBookGenerator.Data;

namespace AudioBookGenerator.ViewModels.Timeline;

/// <summary>Shows if a persona is in a chapter.</summary>
public sealed record PersonaMarkViewModel(string Persona, ChapterRef Chapter, bool IsOn);
