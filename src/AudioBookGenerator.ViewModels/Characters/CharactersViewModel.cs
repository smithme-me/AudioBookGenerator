using System.Collections.ObjectModel;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Core.Stories;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Casting;
using AudioBookGenerator.ViewModels.Interfaces;
using AudioBookGenerator.ViewModels.Timeline;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>The cast of a project: the tree, and beside it the profile of the selected character, or the way to profiles from the books.</summary>
public sealed partial class CharactersViewModel : ObservableObject, ICastPage
{
    private readonly IProjectStore _store;
    private readonly ProjectTimeline _timeline;
    private readonly VoiceTools _voices;
    private readonly NarratorVoice _narratorVoice;
    private readonly IDialogs _dialogs;
    private string? _project;
    private CharacterViewModel[] _all = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFilter))]
    private string _filterText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection), nameof(IsWithoutProfile), nameof(SelectedNode))]
    [NotifyCanExecuteChangedFor(nameof(CopyImagePromptCommand))]
    private CharacterViewModel? _selected;

    /// <summary>True while the page shows <see cref="Casting"/> in place of a profile.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWithoutProfile))]
    private bool _isCasting;

    [ObservableProperty]
    private string? _error;

    internal CharactersViewModel(IAppServices services, ProjectTimeline timeline, VoiceTools voices, CastingViewModel casting, IDialogs dialogs)
    {
        _store = services.Data.Projects;
        _narratorVoice = new NarratorVoice(_store, services.Data.Audio, services.ReadNarratorVoice);
        _timeline = timeline;
        _voices = voices;
        Casting = casting;
        _dialogs = dialogs;
        _timeline.Changed += (_, _) => Selected?.RefreshStory();
    }

    /// <summary>A character has other voice samples.</summary>
    internal event EventHandler? VoicesChanged;

    public CastingViewModel Casting { get; }

    public ObservableCollection<CharacterViewModel> Rows { get; } = [];

    /// <summary>The character or persona whose profile shows. The tree sends null while its nodes change, which is no choice of the user.</summary>
    public ICastNode? SelectedNode
    {
        get => (ICastNode?)Selected?.SelectedPersona ?? Selected;
        set
        {
            if (value is not null)
            {
                Select(value);
            }
        }
    }

    public bool HasFilter => FilterText.Length > 0;

    public bool HasSelection => Selected is not null;

    public bool IsWithoutProfile => !HasSelection && !IsCasting;

    public bool IsEmpty => _all.Length == 0;

    partial void OnSelectedChanged(CharacterViewModel? value)
    {
        if (value is not null)
        {
            // The events and the other characters can be different since this one was last on the page.
            value.RefreshStory();
            IsCasting = false;
        }
    }

    partial void OnFilterTextChanged(string value) => ShowRows();

    [RelayCommand]
    private void ClearFilter() => FilterText = "";

    /// <summary>Null shows an empty page.</summary>
    internal void Open(string? project)
    {
        _project = project;
        _all = [];
        FilterText = "";
        IsCasting = false;
        Reload();
        Selected = Rows.FirstOrDefault();
    }

    /// <summary>Shows who is in the books with these titles, to choose who gets a profile.</summary>
    internal async Task ShowCastingOfAsync(IReadOnlyList<string> books)
    {
        await ShowCastingAsync();
        Casting.Choose(books);
    }

    /// <summary>Shows who is in the books, with only these characters checked.</summary>
    internal async Task ShowCastingOfNamesAsync(IReadOnlyList<string> names)
    {
        await ShowCastingAsync();
        Casting.Select(names);
    }

    /// <summary>Shows the profile, also when the search hides its row.</summary>
    internal void ShowProfileOf(string name)
    {
        FilterText = "";
        Selected = Rows.FirstOrDefault(r => r.Name == name) ?? Selected;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ShowCastingAsync()
    {
        Selected = null;
        IsCasting = true;
        return Casting.OpenAsync(_project);
    }

    /// <summary>The books can be different while the page shows them.</summary>
    internal void ReloadCasting()
    {
        if (IsCasting)
        {
            ShowCastingCommand.Execute(null);
        }
    }

    /// <summary>Hides the personas of all characters, also of those that the search hides.</summary>
    [RelayCommand]
    private void CollapseAll()
    {
        foreach (CharacterViewModel row in _all)
        {
            row.IsExpanded = false;
        }
    }

    /// <summary>Shows what is saved. A row that stays keeps its selection, and the text that the user types in it.</summary>
    internal void Reload()
    {
        Error = null;
        try
        {
            IReadOnlyList<Character> characters = _project is null ? [] : _store.GetCharacters(_project);
            Dictionary<string, CharacterViewModel> known = _all.ToDictionary(c => c.Character.Id, StringComparer.OrdinalIgnoreCase);
            _all = [.. characters.Select(c => RowOf(c, known.GetValueOrDefault(c.Id)))];
            ShowRows();
            Selected?.RefreshStory();
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    /// <summary>The narrator gets its first voice here.</summary>
    /// <exception cref="DataException">The voice cannot be saved.</exception>
    internal void EnsureNarrator()
    {
        if (_project is { } project && _narratorVoice.Ensure(project, [.. _all.Select(c => c.Character)]))
        {
            Reload();
            VoicesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    IReadOnlyList<Character> ICastPage.GetCharacters() => [.. _all.Select(c => c.Character)];

    void ICastPage.Select(ICastNode node) => Select(node);

    void ICastPage.ShowSelection() => OnPropertyChanged(nameof(SelectedNode));

    Task ICastPage.DeleteAsync(CharacterViewModel row) => DeleteAsync(row);

    private void Select(ICastNode node)
    {
        node.Profile.SelectedPersona = node as PersonaViewModel;
        Selected = node.Profile;
        OnPropertyChanged(nameof(SelectedNode));
    }

    void ICastPage.FollowName(string before, string after) => Follow(story => StoryEvents.RenameCharacter(story, before, after));

    [RelayCommand]
    private async Task AddAsync()
    {
        if (_project is not { } project || await _dialogs.AskTextAsync("New character", "Name", "", "Add") is not { } name)
        {
            return;
        }

        Error = null;
        try
        {
            Character saved = _store.SaveCharacter(project, Character.Named(name) with { IsEdited = true });
            FilterText = "";
            Reload();
            Selected = Rows.FirstOrDefault(r => r.Character.Id == saved.Id);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    private async Task DeleteAsync(CharacterViewModel row)
    {
        if (_project is not { } project)
        {
            return;
        }

        string again = row.Character.Facts.Count == 0 ? "" : " A new run on the book can find the character again.";
        string question = $"Delete {row.Name}? This deletes the folder of the character, with all the files in it, and its events.{again}";
        if (!await _dialogs.ConfirmAsync("Delete character", question, "Delete"))
        {
            return;
        }

        try
        {
            _store.DeleteCharacter(project, row.Character.Id);
            Reload();
            FollowDelete(row.Name);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void CopyImagePrompt()
    {
        if (Selected is { ImagePrompt.Length: > 0 } row)
        {
            _dialogs.Copy(row.ImagePrompt);
        }
    }

    private CharacterViewModel RowOf(Character character, CharacterViewModel? known)
    {
        if (known is null)
        {
            VoiceTools voices = _voices with { Project = _project ?? "" };
            var row = new CharacterViewModel(character, new ProfileTools(this, _timeline, voices, _dialogs));
            row.ChangedBeside += (_, _) => VoicesChanged?.Invoke(this, EventArgs.Empty);
            return row;
        }

        known.Show(character);
        return known;
    }

    /// <summary>Another character can have the same name, and then the events are its own now.</summary>
    private void FollowDelete(string name)
    {
        if (!_all.Any(c => Names.AreSame(c.Name, name)))
        {
            Follow(story => StoryEvents.RemoveCharacter(story, name));
        }
    }

    private void Follow(Func<StoryTimeline, StoryTimeline> story)
    {
        try
        {
            _timeline.Change(story);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    Character? ICastPage.Save(string project, Character character)
    {
        Error = null;
        try
        {
            return _store.SaveCharacter(project, character);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
            return null;
        }
    }

    private void ShowRows()
    {
        CharacterViewModel[] rows = [.. _all.Where(r => CharacterFilter.Matches(r.Character, FilterText))];
        Selected = rows.Contains(Selected) ? Selected : null;
        TreeNodes.Show(Rows, rows);
        OnPropertyChanged(nameof(SelectedNode));
        OnPropertyChanged(nameof(IsEmpty));
    }
}
