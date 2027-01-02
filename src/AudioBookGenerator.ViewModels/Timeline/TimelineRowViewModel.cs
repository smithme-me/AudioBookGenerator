using AudioBookGenerator.Core.Stories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Timeline;

/// <summary>A chapter, or an event without a chapter: one line, which opens to the pins that say what happens.</summary>
public sealed partial class TimelineRowViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Opened))]
    private bool _isOpen;

    internal TimelineRowViewModel(
        TimeRow row, string number, string title, IReadOnlyList<PersonaMarkViewModel> personas, IReadOnlyList<PinViewModel> pins)
    {
        Row = row;
        Number = number;
        Title = title;
        Personas = personas;
        Marks = [.. personas.Where(p => p.IsOn)];
        Pins = pins;
        foreach (PinViewModel pin in pins)
        {
            pin.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Preview));
        }
    }

    internal TimeRow Row { get; private set; }

    /// <summary>The same for the same chapter or event after a change.</summary>
    internal TimelineRowKey Key => new(Row.Chapter, Row.Chapter is null ? Row.Events[0] : null);

    /// <summary>What the page shows of this row.</summary>
    internal string Shown => string.Join(
        '\n', [$"{Number}{Title}|{HasCharacter}", .. Personas.Select(p => $"{p.Persona}|{p.IsOn}"), .. Pins.Select(p => p.Shown)]);

    /// <summary>The number of the chapter in its book; empty for a row without a chapter.</summary>
    public string Number { get; }

    /// <summary>Empty for a row without a chapter.</summary>
    public string Title { get; }

    public string? Tip => Row.Chapter is { } chapter ? $"{chapter.Book}, {chapter.Chapter}" : null;

    /// <summary>False for a chapter without the character.</summary>
    public bool HasCharacter { get; internal init; }

    /// <summary>All personas of the character, so that the user can put one in the chapter or take it out.</summary>
    public IReadOnlyList<PersonaMarkViewModel> Personas { get; }

    /// <summary>The personas that are in the chapter.</summary>
    public IReadOnlyList<PersonaMarkViewModel> Marks { get; }

    public IReadOnlyList<PinViewModel> Pins { get; }

    public bool HasPins => Pins.Count > 0;

    /// <summary>What happens, in one line.</summary>
    public string Preview => string.Join(" \u00b7 ", Pins.Select(p => p.Text.ReplaceLineEndings(" ")).Where(t => t.Length > 0));

    /// <summary>This row while it is open, so that the page makes the boxes of an open row only.</summary>
    public TimelineRowViewModel? Opened => IsOpen ? this : null;

    /// <summary>A chapter can have more than one event.</summary>
    public bool CanAdd => Row.Chapter is not null;

    /// <summary>False for an event whose chapter is gone: a new one would be lost too.</summary>
    public bool CanAddBeside => Row.Chapter is not null || Row.Events[0].Chapter is null;

    /// <summary>Takes what is saved now from a row that shows the same, so that the next change finds it.</summary>
    internal void Follow(TimelineRowViewModel same)
    {
        Row = same.Row;
        foreach ((PinViewModel shown, PinViewModel saved) in Pins.Zip(same.Pins))
        {
            shown.Follow(saved);
        }
    }
}
