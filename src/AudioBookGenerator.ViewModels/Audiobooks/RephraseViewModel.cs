using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>One line of the rephrases. It counts only when both of its texts are there.</summary>
public sealed class RephraseViewModel : ObservableObject
{
    private readonly Action _changed;
    private string _text;
    private string _spoken;

    internal RephraseViewModel(string text, string spoken, Action changed)
    {
        _text = text;
        _spoken = spoken;
        _changed = changed;
    }

    /// <summary>The words in the book.</summary>
    [AllowNull]
    public string Text
    {
        get => _text;
        set
        {
            if (SetProperty(ref _text, value?.Trim() ?? ""))
            {
                _changed();
            }
        }
    }

    /// <summary>What the voices say in their place.</summary>
    [AllowNull]
    public string Spoken
    {
        get => _spoken;
        set
        {
            if (SetProperty(ref _spoken, value?.Trim() ?? ""))
            {
                _changed();
            }
        }
    }

    /// <summary>True for a line that the user just added, so that the page puts the cursor in it.</summary>
    public bool IsEmpty => Text.Length == 0 && Spoken.Length == 0;

    internal bool IsComplete => Text.Length > 0 && Spoken.Length > 0;
}
