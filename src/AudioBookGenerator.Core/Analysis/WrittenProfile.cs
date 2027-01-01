using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>What the text model wrote about one character. No personas means that the character has one form only.</summary>
public sealed record WrittenProfile(IReadOnlyDictionary<CharacterField, string> Fields, VoiceTraits? Voice, IReadOnlyList<Persona> Personas);
