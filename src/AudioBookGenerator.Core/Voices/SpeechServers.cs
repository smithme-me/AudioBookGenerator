namespace AudioBookGenerator.Core.Voices;

/// <summary>Where the two speech models are.</summary>
/// <param name="DesignServer">Makes the voices.</param>
/// <param name="CloneServer">Speaks the book.</param>
public sealed record SpeechServers(SpeechServer DesignServer, SpeechServer CloneServer)
{
    public SpeechServer For(SpeechKind kind) => kind == SpeechKind.Design ? DesignServer : CloneServer;
}
