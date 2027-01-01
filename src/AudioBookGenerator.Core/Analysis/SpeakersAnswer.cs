namespace AudioBookGenerator.Core.Analysis;

/// <summary>The answer to the question who says each quote. Each member can be missing.</summary>
internal sealed record SpeakersAnswer(IReadOnlyList<SpeakersAnswer.Saying?>? Speakers)
{
    public sealed record Saying(int? Quote, string? Speaker);
}
