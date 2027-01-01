namespace AudioBookGenerator.Core.Stories;

/// <summary>A book, or the events without a place in one, with the rows from top to bottom.</summary>
public sealed record TimeGroup(string Title, IReadOnlyList<TimeRow> Rows);
