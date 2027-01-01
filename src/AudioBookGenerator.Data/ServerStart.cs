namespace AudioBookGenerator.Data;

/// <summary>A server that answers now.</summary>
/// <param name="Endpoint">The server.</param>
/// <param name="IsNew">False when it already ran.</param>
/// <param name="Stopped">The names of the servers that made room for it.</param>
public sealed record ServerStart(SpeechEndpoint Endpoint, bool IsNew, IReadOnlyList<string> Stopped);
