using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Characters;

/// <summary>A field of the profile: its label for the user, and its meaning, which the user and the text model both read.</summary>
public sealed record FieldInfo(CharacterField Field, FieldSection Section, string Label, string Meaning, bool IsLong);
