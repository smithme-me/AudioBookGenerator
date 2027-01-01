using System.Collections.ObjectModel;
using AudioBookGenerator.ViewModels.Books;
using AudioBookGenerator.ViewModels.Characters;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>The speakers with a voice, or those without one, below a box for all of them.</summary>
public sealed class SpeakerGroupViewModel : ObservableObject
{
    private readonly Action _changed;

    internal SpeakerGroupViewModel(string title, Action changed)
    {
        Title = title;
        _changed = changed;
    }

    /// <summary>Only those that the search finds.</summary>
    public ObservableCollection<SpeakerViewModel> Speakers { get; } = [];

    public string Title => $"{field} ({Speakers.Count})";

    public bool IsEmpty => Speakers.Count == 0;

    /// <summary>For the speakers in the list. Null when only some of them show. The next click then shows all of them.</summary>
    public bool? IsChecked
    {
        get => Checks.Of(Speakers.Count(s => s.IsShown), Speakers.Count);
        set
        {
            bool isShown = IsChecked is null || value == true;
            foreach (SpeakerViewModel speaker in Speakers)
            {
                speaker.Set(isShown);
            }

            _changed();
        }
    }

    internal void Show(IReadOnlyList<SpeakerViewModel> speakers)
    {
        TreeNodes.Show(Speakers, speakers);
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(IsEmpty));
        ShowCheck();
    }

    internal void ShowCheck() => OnPropertyChanged(nameof(IsChecked));
}
