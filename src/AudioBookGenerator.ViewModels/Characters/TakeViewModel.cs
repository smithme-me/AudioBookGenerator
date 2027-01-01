namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>A voice sample that the user can hear. The audiobook speaks with the one that is used.</summary>
public sealed record TakeViewModel(string Id, string Title, string Description, bool IsUsed, int? Seed);
