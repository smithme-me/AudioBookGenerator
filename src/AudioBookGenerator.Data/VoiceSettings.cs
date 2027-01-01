namespace AudioBookGenerator.Data;

/// <summary>How the audiobook speaks with a voice sample. A file can have any number here: <c>VoiceDials</c> in Core gives the safe ones.</summary>
public sealed record VoiceSettings
{
    /// <summary>The language that the speech model finds in the text itself.</summary>
    public const string AnyLanguage = "Auto";

    // Not init: the JSON source generator gives an init property that the file does not have 0 or null, not its initial value.

    /// <summary>Percent of the speed of the sample. The pitch stays.</summary>
    public int Pace { get; set; } = 100;

    /// <summary>Percent of the level that all voices have.</summary>
    public int Volume { get; set; } = 100;

    public string Language { get; set; } = AnyLanguage;

    /// <summary>False when a line has only the voice of the sample, and not its speed, mood and rhythm.</summary>
    public bool CopiesStyle { get; set; } = true;

    /// <summary>In letters: a longer line is spoken in pieces.</summary>
    public int LongestPiece { get; set; } = 400;

    /// <summary>In milliseconds, as the other pauses.</summary>
    public int PauseInLine { get; set; } = 300;

    public int PauseAfterLine { get; set; } = 250;

    public int PauseAfterParagraph { get; set; } = 650;

    public int PauseAfterTitle { get; set; } = 1500;
}
