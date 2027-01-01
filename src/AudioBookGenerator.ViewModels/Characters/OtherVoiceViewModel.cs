using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>A voice sample of another persona or character, to hear it and to use the same voice here.</summary>
public sealed partial class OtherVoiceViewModel(string title, string description, Action play, Action use)
{
    public string Title => title;

    public string Description => description;

    [RelayCommand]
    private void Play() => play();

    [RelayCommand]
    private void Use() => use();
}
