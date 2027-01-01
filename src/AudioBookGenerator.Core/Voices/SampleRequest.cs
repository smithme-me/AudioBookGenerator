namespace AudioBookGenerator.Core.Voices;

/// <summary>What the user wants from the next sample.</summary>
/// <param name="Text">The words.</param>
/// <param name="Seed">Null for a new voice each time.</param>
public sealed record SampleRequest(string Text, int? Seed);
