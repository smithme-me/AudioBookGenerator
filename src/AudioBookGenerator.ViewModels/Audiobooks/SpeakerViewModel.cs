using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>A speaker in the filter of the graph.</summary>
public sealed class SpeakerViewModel : ObservableObject
{
    private readonly Action _changed;
    private bool _isShown;

    internal SpeakerViewModel(LaneViewModel lane, bool isShown, Action changed)
    {
        _changed = changed;
        Lane = lane;
        _isShown = isShown;
    }

    public LaneViewModel Lane { get; }

    /// <summary>False hides the line, and the points of the chapters that the speaker tells.</summary>
    public bool IsShown
    {
        get => _isShown;
        set
        {
            if (SetProperty(ref _isShown, value))
            {
                _changed();
            }
        }
    }

    /// <summary>Without a notice to the graph, for a change of many speakers.</summary>
    internal void Set(bool isShown) => SetProperty(ref _isShown, isShown, nameof(IsShown));
}
