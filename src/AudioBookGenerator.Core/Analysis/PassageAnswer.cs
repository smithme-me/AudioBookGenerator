namespace AudioBookGenerator.Core.Analysis;

/// <summary>The model's answer about a passage. Each part can be missing: not every server keeps to the shape.</summary>
internal sealed record PassageAnswer(IReadOnlyList<PassageAnswer.Person?>? Characters)
{
    internal sealed record Person(string? Name, IReadOnlyList<string?>? Aliases, IReadOnlyList<Statement?>? Facts);

    internal sealed record Statement(string? Field, string? Value, string? Quote);
}
