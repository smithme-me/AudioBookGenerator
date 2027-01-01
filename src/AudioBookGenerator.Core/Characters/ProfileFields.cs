using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Characters;

/// <summary>The fields of a character profile, in the order of the page.</summary>
public static class ProfileFields
{
    /// <summary>The speech server refuses a longer description.</summary>
    public const int LongestVoiceDescription = 1000;

    /// <summary>Not on the profile: the model makes the voice description from these facts.</summary>
    private static readonly FieldInfo s_speech =
        new(CharacterField.SpeakingStyle, FieldSection.Voice, "Way of speech",
            "First how the voice sounds, such as its pitch, accent, rasp or lisp, and what speaks if it is not the mouth, such as a "
            + "translator machine; then the manner and favorite phrases", IsLong: true);

    public static IReadOnlyList<FieldInfo> All { get; } =
    [
        new(CharacterField.Role, FieldSection.Identity, "Role", "What the character is or does, in a few words", IsLong: false),
        new(CharacterField.Species, FieldSection.Identity, "Species", "Human, or the kind of creature, such as giant eagle", IsLong: false),
        new(CharacterField.Age, FieldSection.Identity, "Age", "Age in years, or an estimate such as about 30", IsLong: false),
        new(CharacterField.Gender, FieldSection.Identity, "Gender", "Male, female or another word", IsLong: false),
        new(CharacterField.Summary, FieldSection.Identity, "Summary", "Who the character is, in 2 to 4 sentences", IsLong: true),
        new(CharacterField.Build, FieldSection.Appearance, "Build", "Height, figure and posture", IsLong: false),
        new(CharacterField.Face, FieldSection.Appearance, "Face", "Features of the face, muzzle or beak, and its expression", IsLong: false),
        new(CharacterField.Hair, FieldSection.Appearance, "Hair", "Color, length and style, also a beard, fur, mane or feathers", IsLong: false),
        new(CharacterField.Eyes, FieldSection.Appearance, "Eyes", "Color and shape", IsLong: false),
        new(CharacterField.Skin, FieldSection.Appearance, "Skin", "Color and texture, also scales or hide", IsLong: false),
        new(CharacterField.Clothing, FieldSection.Appearance, "Clothing", "Usual clothes or harness, and what the character carries", IsLong: true),
        new(CharacterField.Marks, FieldSection.Appearance, "Marks", "Scars, tattoos, jewelry and other marks", IsLong: false),
        new(CharacterField.ImagePrompt, FieldSection.Appearance, "Image prompt", "Your own words for the image model", IsLong: true),
        new(CharacterField.Personality, FieldSection.Story, "Personality", "Character, habits, wishes and fears", IsLong: true),
        new(CharacterField.Background, FieldSection.Story, "Background", "Where the character comes from, and what happened before", IsLong: true),
        new(CharacterField.Changes, FieldSection.Development, "Changes",
            "Changes that last: death, a return from death, a new role or rank, a lost limb, a disguise, another personality", IsLong: true),
        new(CharacterField.VoiceDescription, FieldSection.Voice, "Voice", "The sound of the voice, for the speech model", IsLong: true),
        new(CharacterField.Notes, FieldSection.Notes, "Notes", "Your own notes. The text model never changes them", IsLong: true),
    ];

    /// <summary>The texts that the text model writes. It gives the parts of the voice, and the app writes their description.</summary>
    public static IReadOnlyList<FieldInfo> Written { get; } =
        [.. All.Where(f => f.Field is not (CharacterField.Notes or CharacterField.ImagePrompt or CharacterField.VoiceDescription))];

    /// <summary>The fields that a book can state. The model makes the summary and the voice from these.</summary>
    public static IReadOnlyList<FieldInfo> FromBook { get; } = [.. Written.Where(f => f.Field != CharacterField.Summary), s_speech];

    /// <summary>The fields that a persona can have for itself. The rest is the same for all personas of the character.</summary>
    public static IReadOnlyList<FieldInfo> OfPersona { get; } =
        [.. All.Where(f => f.Section != FieldSection.Notes && f.Field is not (CharacterField.Background or CharacterField.Changes))];

    /// <summary>The fields that the text model writes for a persona.</summary>
    public static IReadOnlyList<FieldInfo> WrittenOfPersona { get; } = [.. OfPersona.Intersect(Written)];
}
