using System.Diagnostics.CodeAnalysis;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Timeline;

/// <summary>
/// What happens at one place on the timeline: a scene from the book, an event of the user, or a fact that only shows. A
/// change is saved at once.
/// </summary>
public sealed class PinViewModel : ObservableObject
{
    private readonly Action<PinViewModel>? _save;
    private string _text;

    /// <param name="text">What happens.</param>
    /// <param name="with">The names of the others that take part.</param>
    /// <param name="others">The names of all other characters of the project.</param>
    /// <param name="save">Null for a text that the user cannot change here.</param>
    internal PinViewModel(string text, IReadOnlyList<string> with, IReadOnlyList<string> others, Action<PinViewModel>? save)
    {
        _text = text;
        _save = save;
        With = with;
        People = [.. others.Select(n => new PersonViewModel(n, with.Contains(n), ChangePerson))];
    }

    /// <summary>Set for a pin that shows what the book tells.</summary>
    internal Scene? Scene { get; set; }

    /// <summary>Set for a pin that the user added.</summary>
    internal StoryEvent? Event { get; set; }

    internal IReadOnlyList<string> With { get; private set; }

    [AllowNull]
    public string Text
    {
        get => _text;
        set
        {
            if (SetProperty(ref _text, value ?? ""))
            {
                _save?.Invoke(this);
            }
        }
    }

    public string WithText => With.Count == 0 ? "" : "With " + string.Join(", ", With);

    public IReadOnlyList<PersonViewModel> People { get; }

    /// <summary>The quote behind a fact.</summary>
    public string? Tip { get; internal init; }

    public bool CanChange => _save is not null;

    public bool HasPeople => CanChange && People.Count > 0;

    /// <summary>True for a pin that the user just added, so that the page puts the cursor in it.</summary>
    public bool IsNew { get; internal set; }

    /// <summary>What the page shows of this pin.</summary>
    internal string Shown => $"{Text}|{WithText}|{Tip}|{CanChange}|{string.Join(';', People.Select(p => p.Name))}";

    /// <summary>Takes what is saved now from a pin that shows the same, so that the next change finds it.</summary>
    internal void Follow(PinViewModel same)
    {
        Scene = same.Scene;
        Event = same.Event;
    }

    private void ChangePerson(string name, bool isIn)
    {
        With = isIn ? [.. With, name] : [.. With.Where(n => n != name)];
        OnPropertyChanged(nameof(WithText));
        _save?.Invoke(this);
    }
}
