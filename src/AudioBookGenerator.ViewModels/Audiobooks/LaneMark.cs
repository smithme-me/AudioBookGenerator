namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>The line of one character in a row of the graph.</summary>
/// <param name="Lane">The place of the line, from the left.</param>
/// <param name="ComesFromAbove">The character was in an earlier chapter.</param>
/// <param name="GoesOnBelow">The character comes back in a later chapter.</param>
/// <param name="IsHere">The character is in this chapter, or in this closed book.</param>
public sealed record LaneMark(int Lane, bool ComesFromAbove, bool GoesOnBelow, bool IsHere);
