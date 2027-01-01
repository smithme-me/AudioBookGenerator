namespace AudioBookGenerator.Data;

/// <summary>What makes the sound of a voice. The names are in the saved files.</summary>
public enum VoiceKind
{
    Person,
    Machine,

    /// <summary>A creature that speaks with its own mouth.</summary>
    Creature,

    /// <summary>The character makes only sounds, or none.</summary>
    None,
}
