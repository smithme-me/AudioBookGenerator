namespace AudioBookGenerator.Core.Analysis;

/// <summary>The model's answer about the personas of a character. Each part can be missing.</summary>
internal sealed record PersonasAnswer(IReadOnlyList<PersonasAnswer.Form?>? Personas)
{
    internal sealed record Form(string? Name, IReadOnlyList<int>? Chapters, Dictionary<string, string>? Fields, VoiceAnswer? Voice);
}
