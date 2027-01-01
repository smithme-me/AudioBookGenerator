namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Who tells a chapter.</summary>
/// <param name="Speaker">The name of a character, or <see cref="Roles.Narrator"/>.</param>
/// <param name="Persona">Null for the shared profile.</param>
public sealed record Narrator(string Speaker, string? Persona)
{
    public static Narrator Standard { get; } = new(Roles.Narrator, Persona: null);

    public string Label => Persona is null ? Speaker : $"{Speaker} ({Persona})";
}
