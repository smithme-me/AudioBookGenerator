namespace AudioBookGenerator.Data;

/// <summary>Words that the audiobook says in another spelling, because the speech model says the real one wrong.</summary>
/// <param name="Text">The words in the book.</param>
/// <param name="Spoken">What the speech model gets in their place.</param>
public sealed record Rephrase(string Text, string Spoken);
