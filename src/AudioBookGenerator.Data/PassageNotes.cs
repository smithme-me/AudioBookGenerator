namespace AudioBookGenerator.Data;

/// <summary>Everything that the model found in one passage.</summary>
public sealed record PassageNotes(IReadOnlyList<Sighting> Sightings);
