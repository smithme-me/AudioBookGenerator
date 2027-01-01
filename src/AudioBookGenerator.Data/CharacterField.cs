namespace AudioBookGenerator.Data;

/// <summary>The parts of a character profile. The names are in the saved files, so a new name needs a migration.</summary>
public enum CharacterField
{
    Role,
    Species,
    Age,
    Gender,
    Summary,
    Build,
    Face,
    Hair,
    Eyes,
    Skin,
    Clothing,
    Marks,
    ImagePrompt,
    Personality,
    Background,

    /// <summary>Only in files from older versions, which would not load without this name.</summary>
    Relationships,

    Changes,
    SpeakingStyle,
    VoiceDescription,
    Notes,
}
