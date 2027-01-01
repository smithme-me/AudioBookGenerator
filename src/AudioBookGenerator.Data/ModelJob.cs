namespace AudioBookGenerator.Data;

/// <summary>The work that a text model does, each with its own level of thinking. The names are in the settings file.</summary>
public enum ModelJob
{
    /// <summary>What the names of a book mean.</summary>
    FindCharacters,

    /// <summary>The parts of a chapter about one character.</summary>
    ReadAboutCharacter,

    /// <summary>A passage, for all characters in it.</summary>
    ReadEveryWord,

    /// <summary>Also the personas.</summary>
    WriteProfile,

    /// <summary>Who says each quote.</summary>
    FindSpeakers,

    /// <summary>A prompt of the user.</summary>
    Test,
}
