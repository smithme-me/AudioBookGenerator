namespace AudioBookGenerator.Core.Casting;

/// <summary>The model's answer about names that look like each other. The numbers start at 1.</summary>
internal sealed record PairsAnswer(IReadOnlyList<PairsAnswer.Pair?>? Pairs)
{
    internal sealed record Pair(int Number, string? Same);
}
