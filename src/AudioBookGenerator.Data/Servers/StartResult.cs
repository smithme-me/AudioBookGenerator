namespace AudioBookGenerator.Data.Servers;

/// <summary>What the command <c>start</c> writes.</summary>
internal sealed record StartResult(string? Address, string? Model, bool Started, IReadOnlyList<string>? Stopped);
