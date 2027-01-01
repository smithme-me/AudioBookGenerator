using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>Someone who can tell the selected chapters.</summary>
public sealed partial class NarratorChoiceViewModel(string title, string hint, bool hasVoice, Action choose)
{
    public string Title => title;

    /// <summary>What the choice does; empty when the title says it.</summary>
    public string Hint => hint;

    /// <summary>False when the app must first make a voice for the character.</summary>
    public bool HasVoice => hasVoice;

    [RelayCommand]
    private void Choose() => choose();
}
