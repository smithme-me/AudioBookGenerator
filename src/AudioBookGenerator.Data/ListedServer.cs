namespace AudioBookGenerator.Data;

/// <summary>A speech server in the list of TTS Server Manager.</summary>
/// <param name="Name">The name that the user gave it.</param>
/// <param name="Address">Where it answers.</param>
/// <param name="Model">Null when it is not known, for a server that the user runs and that does not answer.</param>
/// <param name="IsRunning">It answers now, with this model.</param>
public sealed record ListedServer(string Name, string Address, string? Model, bool IsRunning);
