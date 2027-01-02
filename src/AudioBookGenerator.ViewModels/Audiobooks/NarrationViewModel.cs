using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Books;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>Who tells the chapters: the standard narrator, a character, or one persona of a character.</summary>
public sealed partial class NarrationViewModel : ObservableObject
{
    private readonly IProjectStore _store;
    private readonly BookTreeViewModel _tree;
    private readonly RunViewModel _run;
    private NarratorChoiceViewModel[] _all = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Choices))]
    private string _filterText = "";

    internal NarrationViewModel(IProjectStore store, BookTreeViewModel tree, RunViewModel run)
    {
        _store = store;
        _tree = tree;
        _run = run;
    }

    /// <summary>The profile of a character is different now.</summary>
    internal event EventHandler? Changed;

    internal string? Project { get; set; }

    public string Question { get; private set; } = "";

    /// <summary>False when no chapter is checked.</summary>
    public bool CanChoose { get; private set; }

    public IReadOnlyList<NarratorChoiceViewModel> Choices { get; private set; } = [];

    partial void OnFilterTextChanged(string value) =>
        Choices = [.. _all.Where(c => c.Title.Contains(value.Trim(), StringComparison.CurrentCultureIgnoreCase))];

    /// <summary>Shows the narrator at each chapter. The Characters page can change a name or a persona.</summary>
    internal void Show() => Try(project =>
    {
        IReadOnlyList<Character> characters = _store.GetCharacters(project);
        foreach (ChapterViewModel chapter in _tree.Chapters)
        {
            chapter.Teller = Narrators.Of(chapter.Reference, characters);
        }
    });

    /// <summary>For the moment that the list opens.</summary>
    [RelayCommand]
    private void List() => Try(project =>
    {
        int count = _tree.Chapters.Count(c => c.IsChecked);
        CanChoose = count > 0;
        Question = count switch
        {
            0 => "Select one or more chapters first.",
            1 => "Who tells the selected chapter?",
            _ => $"Who tells the {count} selected chapters?",
        };

        IEnumerable<Character> characters = _store.GetCharacters(project).Where(c => !Roles.IsStandard(c));

        var nobody = new NarratorChoiceViewModel(
            Narrator.Standard.Label, "Nobody in the story", hasVoice: true, () => Choose(characterId: null, persona: null));

        _all = [nobody, .. characters.SelectMany(ChoicesOf).OrderBy(c => !c.HasVoice)];
        FilterText = "";
        Choices = _all;
        OnPropertyChanged(nameof(CanChoose));
        OnPropertyChanged(nameof(Question));
        OnPropertyChanged(nameof(Choices));
    });

    private IEnumerable<NarratorChoiceViewModel> ChoicesOf(Character character)
    {
        string hint = character.Personas.Count == 0 ? "" : "In each chapter as the persona that is there";
        IEnumerable<Narrator> personas = character.Personas.Select(p => new Narrator(character.Name, p.Name));
        return
        [
            ChoiceOf(character, new Narrator(character.Name, Persona: null), hint),
            .. personas.Select(p => ChoiceOf(character, p, "Always as this persona")),
        ];
    }

    private NarratorChoiceViewModel ChoiceOf(Character character, Narrator narrator, string hint) =>
        new(narrator.Label, hint, character.Voices.Count > 0, () => Choose(character.Id, narrator.Persona));

    private void Choose(string? characterId, string? persona) => Try(project =>
    {
        ChapterRef[] chapters = [.. _tree.Chapters.Where(c => c.IsChecked).Select(c => c.Reference)];
        try
        {
            foreach (Character character in Narrators.Set(_store.GetCharacters(project), chapters, characterId, persona))
            {
                _store.SaveCharacter(project, character);
            }
        }
        finally
        {
            // After a failure, some of the profiles can be saved.
            Changed?.Invoke(this, EventArgs.Empty);
        }
    });

    private void Try(Action<string> action)
    {
        if (Project is not { } project)
        {
            return;
        }

        try
        {
            action(project);
        }
        catch (DataException ex)
        {
            _run.Fail(ex.Message);
        }
    }
}
