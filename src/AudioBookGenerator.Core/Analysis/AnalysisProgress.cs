namespace AudioBookGenerator.Core.Analysis;

/// <summary>The step that starts now: number <paramref name="Step"/> of <paramref name="Steps"/>, which counts from 1.</summary>
public sealed record AnalysisProgress(AnalysisStage Stage, int Step, int Steps, string Subject);
