namespace AudioBookGenerator.Core.Voices;

/// <summary>What the model on a speech server does. A server has one model.</summary>
public enum SpeechKind
{
    /// <summary>Makes a new voice from a description.</summary>
    Design,

    /// <summary>Speaks a text in the voice of a clip.</summary>
    Clone,
}
