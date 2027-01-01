using System.Diagnostics.CodeAnalysis;

namespace AudioBookGenerator.Data;

/// <summary>A character profile. The id is the name of its folder. A field that nobody filled in is not in <see cref="Fields"/>.</summary>
public sealed record Character(
    string Id,
    string Name,
    IReadOnlyList<string> Aliases,
    IReadOnlyDictionary<CharacterField, string> Fields,
    IReadOnlyList<Fact> Facts,
    IReadOnlyList<Persona> Personas,
    IReadOnlyList<ChapterRef> Chapters,
    IReadOnlyList<VoiceTake> Voices,
    bool IsEdited)
{
    /// <summary>What happens to the character in each chapter. A file from an older version does not have it.</summary>
    [AllowNull]
    public IReadOnlyList<Scene> Scenes { get => field ?? []; init; }

    /// <summary>The chapters that the character tells, as <see cref="Scenes"/> for an older file.</summary>
    [AllowNull]
    public IReadOnlyList<Narration> Narrations { get => field ?? []; init; }

    /// <summary>Null in a file from an older version, and when nobody described the voice by its parts.</summary>
    public VoiceTraits? Voice { get; init; }

    public static Character Named(string name) =>
        new("", name, [], new Dictionary<CharacterField, string>(), [], [], [], [], IsEdited: false);

    /// <summary>Empty when the profile does not have the field.</summary>
    public string Get(CharacterField field) => Fields.GetValueOrDefault(field, "");
}
