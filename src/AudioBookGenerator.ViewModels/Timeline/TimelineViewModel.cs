using System.Collections.ObjectModel;
using System.ComponentModel;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Core.Stories;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Characters;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Timeline;

/// <summary>
/// The development of one character, from top to bottom: a row for each chapter or event. A click on a row opens it,
/// and shows the pins that say what happens there, and the personas.
/// </summary>
public sealed partial class TimelineViewModel : ObservableObject
{
    private readonly CharacterViewModel _owner;
    private readonly ProfileTools _tools;
    private readonly ProjectTimeline _project;

    [ObservableProperty]
    private string? _error;

    internal TimelineViewModel(CharacterViewModel owner, ProfileTools tools)
    {
        _owner = owner;
        _tools = tools;
        _project = tools.Timeline;
        Groups = [.. Build()];
    }

    public ObservableCollection<TimelineGroupViewModel> Groups { get; }

    private Character Character => _owner.Character;

    /// <summary>Shows what is saved, and makes only the groups and the rows that differ.</summary>
    internal void Refresh()
    {
        HashSet<TimelineRowKey> open = [.. RowsOf(Groups).Where(r => r.IsOpen).Select(r => r.Key)];
        List<TimelineGroupViewModel> known = [.. Groups];
        List<TimelineGroupViewModel> groups = [];
        foreach (TimelineGroupViewModel group in Build())
        {
            foreach (TimelineRowViewModel row in group.Rows)
            {
                row.IsOpen = open.Contains(row.Key);
            }

            TimelineGroupViewModel? same = known.Find(g => g.Title == group.Title);
            if (same is not null)
            {
                known.Remove(same);
                same.Follow(group);
            }

            groups.Add(same ?? group);
        }

        TreeNodes.Show(Groups, groups);
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName: null));
    }

    [RelayCommand]
    private void Toggle(PersonaMarkViewModel mark)
    {
        _owner.TogglePersona(mark.Persona, mark.Chapter);
        Refresh();
    }

    [RelayCommand]
    private void AddToRow(TimelineRowViewModel row)
    {
        var added = new StoryEvent("", [Character.Name], row.Row.Chapter);
        Add(added, t => StoryEvents.Add(t, added));
    }

    [RelayCommand]
    private void AddBelow(TimelineRowViewModel row) => AddBeside(row, isBefore: false);

    /// <summary>Above the first row of the group.</summary>
    [RelayCommand]
    private void AddToTop(TimelineGroupViewModel group) => AddBeside(group.Rows[0], isBefore: true);

    [RelayCommand]
    private async Task DeletePinAsync(PinViewModel pin)
    {
        string question = $"Delete \u201c{pin.Text}\u201d?";
        if (pin.Text.Length > 0 && !await _tools.Dialogs.ConfirmAsync("Delete from the timeline", question, "Delete"))
        {
            return;
        }

        if (pin.Event is { } removed)
        {
            Change(t => StoryEvents.Remove(t, removed));
        }
        else if (pin.Scene is { } scene)
        {
            _owner.ChangeScene(scene, scene with { Text = "", IsEdited = true });
            Refresh();
        }
    }

    private void AddBeside(TimelineRowViewModel row, bool isBefore)
    {
        StoryEvent added = StoryEvents.Beside(row.Row, isBefore, Character.Name);
        Add(added, t => StoryEvents.Insert(t, added, row.Row, isBefore));
    }

    private void Add(StoryEvent added, Func<StoryTimeline, StoryTimeline> change)
    {
        Change(change);
        foreach (TimelineRowViewModel row in RowsOf(Groups))
        {
            if (row.Pins.FirstOrDefault(p => p.Event == added) is { } pin)
            {
                pin.IsNew = true;
                row.IsOpen = true;
                return;
            }
        }
    }

    private void SaveEvent(PinViewModel pin)
    {
        if (pin.Event is { } before)
        {
            Change(t => StoryEvents.Change(t, before, before with { Text = pin.Text, Characters = [Character.Name, .. pin.With] }));
        }
    }

    private void SaveScene(PinViewModel pin)
    {
        if (pin.Scene is { } before)
        {
            _owner.ChangeScene(before, before with { Text = pin.Text, With = pin.With, IsEdited = true });
            Refresh();
        }
    }

    private void Change(Func<StoryTimeline, StoryTimeline> change)
    {
        Error = null;
        try
        {
            _project.Change(change);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    private IReadOnlyList<TimelineGroupViewModel> Build()
    {
        IReadOnlyList<Character> all = _tools.Page.GetCharacters();
        string[] others = [.. all.Where(c => c.Id != Character.Id).Select(c => c.Name).Distinct()];
        return
        [
            .. _project.Groups
                .Select(g => (g.Title, Rows: g.Rows.Select(r => RowOf(r, all, others)).Where(r => r.CanAdd || r.HasPins).ToArray()))
                .Where(g => g.Rows.Length > 0).Select(g => new TimelineGroupViewModel(g.Title, g.Rows)),
        ];
    }

    private TimelineRowViewModel RowOf(TimeRow row, IReadOnlyList<Character> all, IReadOnlyList<string> others)
    {
        if (row.Chapter is not { } chapter)
        {
            return new TimelineRowViewModel(row, "", "", [], [.. EventsOf(row, all, others)]) { HasCharacter = true };
        }

        int number = _project.Chapters.Where(c => c.Book == chapter.Book).TakeWhile(c => c != chapter).Count() + 1;

        PersonaMarkViewModel[] personas =
            [.. Character.Personas.Select(p => new PersonaMarkViewModel(p.Name, chapter, p.Chapters.Contains(chapter)))];

        PinViewModel[] pins = [.. ScenesOf(chapter, all, others), .. EventsOf(row, all, others)];
        bool hasCharacter = Character.Chapters.Contains(chapter);
        return new TimelineRowViewModel(row, $"{number}", chapter.Chapter, personas, pins) { HasCharacter = hasCharacter };
    }

    /// <summary>The changes stand in for the scene of a chapter that an older version read.</summary>
    private IEnumerable<PinViewModel> ScenesOf(ChapterRef chapter, IReadOnlyList<Character> all, IReadOnlyList<string> others)
    {
        Scene[] scenes = [.. Character.Scenes.Where(s => s.Chapter == chapter)];
        if (scenes.Length > 0)
        {
            return scenes.Where(s => s.Text.Length > 0).Select(s => new PinViewModel(s.Text, OthersIn(s.With, all), others, SaveScene) { Scene = s });
        }

        return Character.Facts.Where(f => f.Field == CharacterField.Changes && f.Chapter == chapter)
            .Select(f => new PinViewModel(f.Value, [], [], save: null) { Tip = $"\u201c{f.Quote}\u201d" });
    }

    private IEnumerable<PinViewModel> EventsOf(TimeRow row, IReadOnlyList<Character> all, IReadOnlyList<string> others) =>
        row.Events.Where(e => e.Characters.Any(n => Names.Find(all, n)?.Id == Character.Id))
            .Select(e => new PinViewModel(e.Text, OthersIn(e.Characters, all), others, SaveEvent) { Event = e });

    /// <summary>The main names, so that an alias and its character are one. A name without a profile stays.</summary>
    private string[] OthersIn(IReadOnlyList<string> names, IReadOnlyList<Character> all) =>
        [.. names.Select(n => Names.Find(all, n)?.Name ?? n).Where(n => n != Character.Name).Distinct()];

    private static IEnumerable<TimelineRowViewModel> RowsOf(IEnumerable<TimelineGroupViewModel> groups) => groups.SelectMany(g => g.Rows);
}
