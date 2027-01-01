namespace AudioBookGenerator.Core.Analysis;

/// <summary>The model's answer about one character. Each part can be missing: not every server keeps to the shape.</summary>
internal sealed record CharacterAnswer(
    IReadOnlyList<string?>? Aliases, IReadOnlyList<PassageAnswer.Statement?>? Facts, string? Summary, IReadOnlyList<string?>? With);
