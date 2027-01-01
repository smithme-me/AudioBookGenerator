namespace AudioBookGenerator.Core.Voices;

/// <summary>Where the two speech models are.</summary>
/// <param name="DesignServer">Makes the voices.</param>
/// <param name="CloneServer">Speaks the book.</param>
public sealed record SpeechServers(SpeechServer DesignServer, SpeechServer CloneServer)
{
    /// <summary>The model of Ollama that must leave the graphics card before a server starts; null when there is room for both.</summary>
    public string? TextModel { get; init; }

    public SpeechServer For(SpeechKind kind) => kind == SpeechKind.Design ? DesignServer : CloneServer;
}
