namespace AudioBookGenerator.Core.Casting;

/// <summary>The model's answer about the words. Each part can be missing: not every server keeps to the shape.</summary>
internal sealed record NamesAnswer(IReadOnlyList<NamesAnswer.Entry?>? Names)
{
    internal sealed record Entry(string? Word, string? Kind, string? FullName);
}
