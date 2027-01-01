namespace AudioBookGenerator.Core.Audiobooks;

public enum AudiobookStage
{
    /// <summary>The text model finds the speakers.</summary>
    Script,

    /// <summary>The speech server starts, or changes its model.</summary>
    Starting,

    /// <summary>The speech model makes voices for characters without one.</summary>
    Voices,

    Speech,
}
