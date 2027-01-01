using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Timeline;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>A character in the tree, with its personas below it, and the profile beside the tree. Each change is saved at once.</summary>
public sealed partial class CharacterViewModel : ObservableObject, ICastNode
{
    private static readonly char[] s_separators = [';', ':', '|', '\r', '\n'];

    private readonly ProfileTools _tools;
    private readonly Lazy<TimelineViewModel> _timeline;

    /// <summary>The persona that the profile shows; null for the character itself.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPersona))]
    private PersonaViewModel? _selectedPersona;

    [ObservableProperty]
    private bool _isExpanded;

    internal CharacterViewModel(Character character, ProfileTools tools)
    {
        _tools = tools;
        Character = character;
        _timeline = new Lazy<TimelineViewModel>(() => new TimelineViewModel(this, tools));
        Voice = new VoiceViewModel(this, tools);
        ShowPersonas();
        Sections = CreateSections();
        Voice.Show();
    }

    /// <summary>The user made, chose or deleted a voice sample, or changed a scene.</summary>
    internal event EventHandler? ChangedBeside;

    internal Character Character { get; private set; }

    CharacterViewModel ICastNode.Profile => this;

    /// <summary>The texts of the profile, by the tab that shows them. A persona has no text about its development.</summary>
    public IReadOnlyList<SectionViewModel> Identity => SectionsOf(FieldSection.Identity, FieldSection.Story, FieldSection.Notes);

    public IReadOnlyList<SectionViewModel> Appearance => SectionsOf(FieldSection.Appearance);

    public IReadOnlyList<SectionViewModel> Development => SectionsOf(FieldSection.Development);

    internal IReadOnlyList<SectionViewModel> Sections { get; private set; }

    public ObservableCollection<PersonaViewModel> Personas { get; } = [];

    public VoiceViewModel Voice { get; }

    /// <summary>The description of the voice, which stands beside the samples and not in the sections.</summary>
    public FieldViewModel VoiceText { get; private set; }

    /// <summary>Made on the first use: only the selected character shows it.</summary>
    public TimelineViewModel Timeline => _timeline.Value;

    public bool HasPersona => PersonaName is not null;

    public bool HasSample => HasSampleOf(persona: null);

    /// <summary>The old name stays as an alias, so that the text model still knows the character by it.</summary>
    [AllowNull]
    public string Name
    {
        get => Character.Name;
        set
        {
            string name = value?.Trim() ?? "";
            if (name.Length > 0 && name != Character.Name)
            {
                string before = Character.Name;
                Change(Character with { Name = name, Aliases = Names.Join(name, Character.Aliases, [before]) });
                _tools.Page.FollowName(before, name);
                OnPropertyChanged(nameof(Aliases));
            }

            OnPropertyChanged();
        }
    }

    /// <summary>The other names. A comma does not separate them: a name can have one.</summary>
    [AllowNull]
    public string Aliases
    {
        get => string.Join("; ", Character.Aliases);
        set
        {
            IReadOnlyList<string> aliases = Names.Join(Character.Name, (value ?? "").Split(s_separators, StringSplitOptions.None), []);
            if (!aliases.SequenceEqual(Character.Aliases))
            {
                Change(Character with { Aliases = aliases });
            }

            OnPropertyChanged();
        }
    }

    /// <summary>For the selected persona. It follows the appearance until the user changes it; an empty text lets it follow again.</summary>
    [AllowNull]
    public string ImagePrompt
    {
        get => Core.Characters.ImagePrompt.Of(Character, PersonaName);
        set
        {
            Character changed = Core.Characters.ImagePrompt.SetOwn(Character, PersonaName, value ?? "");
            string own = Core.Characters.ImagePrompt.Own(changed, PersonaName);
            if (own != Core.Characters.ImagePrompt.Own(Character, PersonaName))
            {
                Change(changed);
            }

            ShowLooks();
        }
    }

    public bool HasOwnImagePrompt => Core.Characters.ImagePrompt.Own(Character, PersonaName).Length > 0;

    internal string? PersonaName => SelectedPersona?.Name;

    internal void Show(Character character)
    {
        Character = character;
        ShowPersonas();
        ShowFields();
        Voice.Show();
        ShowSamples();
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName: null));
    }

    internal bool HasSampleOf(string? persona) => Takes.Of(Character, persona).Count > 0;

    /// <summary>For a change outside this profile: of the chapters, the events or another character.</summary>
    internal void RefreshStory()
    {
        Voice.ShowOthers();
        if (_timeline.IsValueCreated)
        {
            Timeline.Refresh();
        }
    }

    partial void OnSelectedPersonaChanged(PersonaViewModel? value) => ShowProfile();

    private void ShowProfile()
    {
        Sections = CreateSections();
        OnPropertyChanged(nameof(Identity));
        OnPropertyChanged(nameof(Appearance));
        OnPropertyChanged(nameof(Development));
        OnPropertyChanged(nameof(VoiceText));
        ShowLooks();
        Voice.Show();
    }

    /// <summary>The prompt follows the appearance again.</summary>
    [RelayCommand]
    private void ResetImagePrompt() => ImagePrompt = "";

    [RelayCommand]
    private async Task AddPersonaAsync()
    {
        if (await _tools.Dialogs.AskTextAsync("New persona", $"A stage or another side of {Name}, such as Child or Ghost", "", "Add") is { } name)
        {
            ChangePersonas(Core.Characters.Personas.Add(Character, name));
            IsExpanded = true;
            _tools.Page.Select(Personas.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? (ICastNode)this);
        }
    }

    [RelayCommand]
    private Task DeleteAsync() => _tools.Page.DeleteAsync(this);

    internal async Task RenamePersonaAsync(PersonaViewModel persona)
    {
        if (await _tools.Dialogs.AskTextAsync("Rename persona", "Name", persona.Name, "Rename") is not { } name)
        {
            return;
        }

        Character changed = Core.Characters.Personas.Rename(Character, persona.Name, name);
        if (changed != Character)
        {
            // Before the change, which finds the node by its name.
            persona.Name = name;
            ChangePersonas(changed);
            if (persona == SelectedPersona)
            {
                ShowProfile();
            }
        }
    }

    internal async Task DeletePersonaAsync(PersonaViewModel persona)
    {
        if (await _tools.Dialogs.ConfirmAsync("Delete persona", $"Delete {persona.Name}? The profile of {Name} stays.", "Delete"))
        {
            ChangePersonas(Core.Characters.Personas.Remove(Character, persona.Name));
        }
    }

    internal void TogglePersona(string persona, ChapterRef chapter)
    {
        Change(Core.Characters.Personas.Toggle(Character, persona, chapter));
        ShowFields();
    }

    private void ShowFields()
    {
        VoiceText.Show(Character);
        foreach (FieldViewModel field in Sections.SelectMany(s => s.Fields))
        {
            field.Show(Character);
        }
    }

    internal void ChangeScene(Scene before, Scene after) =>
        ChangeBeside(c => c with { Scenes = [.. c.Scenes.Select(s => s == before ? after : s)] });

    /// <summary>A sample or a scene is no change of the texts, so a run on the book can still write the profile again.</summary>
    internal void ChangeBeside(Func<Character, Character> change)
    {
        Character changed = change(Character);
        Character = Save(changed) ?? changed;
        ShowSamples();
        ChangedBeside?.Invoke(this, EventArgs.Empty);
    }

    private void ShowSamples()
    {
        OnPropertyChanged(nameof(HasSample));
        foreach (PersonaViewModel persona in Personas)
        {
            persona.ShowSample();
        }
    }

    private void ChangePersonas(Character character)
    {
        if (character != Character)
        {
            Change(character);
            ShowPersonas();
            RefreshStory();
        }
    }

    /// <summary>A persona that stays keeps its node.</summary>
    private void ShowPersonas()
    {
        PersonaViewModel[] personas =
            [.. Character.Personas.Select(p => Personas.FirstOrDefault(n => n.Name == p.Name) ?? new PersonaViewModel(this, p.Name))];

        if (SelectedPersona is { } selected && !personas.Contains(selected))
        {
            SelectedPersona = null;
            _tools.Page.ShowSelection();
        }

        TreeNodes.Show(Personas, personas);
    }

    [MemberNotNull(nameof(VoiceText))]
    private SectionViewModel[] CreateSections()
    {
        IReadOnlyList<FieldInfo> infos = HasPersona ? ProfileFields.OfPersona : ProfileFields.All;
        VoiceText = FieldOf(infos.Single(f => f.Field == CharacterField.VoiceDescription));

        IEnumerable<IGrouping<FieldSection, FieldInfo>> groups =
            infos.Where(f => f.Field is not (CharacterField.VoiceDescription or CharacterField.ImagePrompt)).GroupBy(f => f.Section);

        return [.. groups.Select(s => new SectionViewModel(s.Key, TitleOf(s.Key), [.. s.Select(FieldOf)]))];
    }

    private SectionViewModel[] SectionsOf(params IReadOnlyList<FieldSection> sections) => [.. Sections.Where(s => sections.Contains(s.Section))];

    private FieldViewModel FieldOf(FieldInfo info) => new(info, Character, PersonaName, ChangeField);

    private void ChangeField(CharacterField field, string text)
    {
        Change(Core.Characters.Personas.SetField(Character, PersonaName, field, text));
        ShowLooks();
        Voice.ShowText();
    }

    /// <param name="voice">The parts of the voice.</param>
    /// <param name="description">Null to leave the text of the user as it is.</param>
    internal void ChangeVoice(VoiceTraits voice, string? description)
    {
        Character changed = Core.Characters.Personas.SetVoice(Character, PersonaName, voice);
        Change(description is null
            ? changed
            : Core.Characters.Personas.SetField(changed, PersonaName, CharacterField.VoiceDescription, description));

        VoiceText.Show(Character);
    }

    private void ShowLooks()
    {
        OnPropertyChanged(nameof(ImagePrompt));
        OnPropertyChanged(nameof(HasOwnImagePrompt));
    }

    // After a failed save the page keeps the text, and the next change saves it too.
    private void Change(Character character)
    {
        Character edited = character with { IsEdited = true };
        Character = Save(edited) ?? edited;
    }

    private Character? Save(Character character) => _tools.Page.Save(_tools.Voices.Project, character);

    /// <summary>Empty where the tab, or the only field of the section, says the same.</summary>
    private static string TitleOf(FieldSection section) => section switch
    {
        FieldSection.Story => "Personality and story",
        _ => "",
    };
}
