namespace AudioBookGenerator.Core.Analysis;

/// <summary>What a run did.</summary>
/// <param name="Written">The characters that got a new profile.</param>
/// <param name="Minor">The characters about which the book says too little for a profile.</param>
/// <param name="FailedPassages">The number of passages without an answer; a new run reads them again.</param>
public sealed record AnalysisResult(IReadOnlyList<string> Written, IReadOnlyList<string> Minor, int FailedPassages);
