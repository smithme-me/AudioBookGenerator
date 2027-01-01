namespace AudioBookGenerator.Core.Books;

/// <summary>The chapters that an import found, before it writes a file.</summary>
public sealed record ImportPlan(string Title, IReadOnlyList<Chapter> Chapters);
