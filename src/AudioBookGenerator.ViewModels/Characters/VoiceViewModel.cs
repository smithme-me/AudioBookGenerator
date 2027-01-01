using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>
/// The voice of the character, or of its selected persona: change the description, make a sample, hear it, and pick the best
/// one for the audiobook.
/// </summary>
public sealed partial class VoiceViewModel : ObservableObject
{
    private readonly CharacterViewModel _owner;
    private readonly VoiceTools _tools;
    private readonly ICastPage _page;
    private readonly IDialogs _dialogs;

    /// <summary>What the last rehearsal said, so that a new sample never keeps a sound with other settings.</summary>
    private (string? TakeId, VoiceSettings Settings)? _heard;

    [ObservableProperty]
    private string? _status;

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MakeCommand), nameof(RehearseCommand), nameof(KeepCommand))]
    private bool _isBusy;

    /// <summary>True when the page shows the form with the chart, and not the text box.</summary>
    [ObservableProperty]
    private bool _isGuided;

    private bool _hadParts;

    internal VoiceViewModel(CharacterViewModel owner, ProfileTools tools)
    {
        _owner = owner;
        _tools = tools.Voices;
        _page = tools.Page;
        _dialogs = tools.Dialogs;
        Settings = new VoiceSettingsViewModel(FollowDraft);
        Guide = new VoiceGuideViewModel(ChangeParts);
    }

    public IReadOnlyList<TakeViewModel> Samples { get; private set; } = [];

    public bool HasUnused => Samples.Any(s => !s.IsUsed);

    /// <summary>For the sample that the user customizes.</summary>
    public VoiceSettingsViewModel Settings { get; }

    public VoiceGuideViewModel Guide { get; }

    /// <summary>The description that the form gives.</summary>
    public string GuideText => VoiceWriter.Describe(Parts);

    /// <summary>True when somebody wrote the description by hand. The form then does not replace it before the user asks.</summary>
    public bool HasOwnText => _owner.VoiceText.Text.Length > 0 && _owner.VoiceText.Text != GuideText;

    /// <summary>Of the persona, or of its character when it has none.</summary>
    private VoiceTraits Parts => Personas.View(_owner.Character, _owner.PersonaName).Voice ?? new VoiceTraits();

    /// <summary>The voices that someone else has. <see cref="ListOthersCommand"/> fills it.</summary>
    public IReadOnlyList<OtherVoiceViewModel> Others { get; private set; } = [];

    /// <summary>Which voice speaks for a persona without its own.</summary>
    public string? Hint { get; private set; }

    /// <summary>What the next sample says. An empty text gives the standard one.</summary>
    [AllowNull]
    public string SampleText
    {
        get => field ?? Takes.SampleText(_owner.Name);
        set
        {
            field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            OnPropertyChanged();
        }
    }

    /// <summary>The seed of the next sample. Empty, or a text that is no seed, gives a new voice each time.</summary>
    [AllowNull]
    public string Seed
    {
        get => SeedNumber?.ToString(CultureInfo.InvariantCulture) ?? "";
        set
        {
            SeedNumber = int.TryParse(value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int seed) ? seed : null;
            OnPropertyChanged();
        }
    }

    private int? SeedNumber { get; set; }

    internal void Show()
    {
        IReadOnlyList<VoiceTake> takes = Takes.Of(_owner.Character, _owner.PersonaName);
        Samples = [.. takes.Select((t, i) => new TakeViewModel(t.Id, $"Sample {i + 1}", DescriptionOf(t), t.IsUsed, t.Seed)).Reverse()];
        bool isShared = _owner.PersonaName is not null && Takes.VoiceOwner(_owner.Character, _owner.PersonaName) is null;

        Hint = isShared ? $"Speaks with the voice of {_owner.Name}" : null;
        Settings.Follow(Samples.FirstOrDefault(s => s.Id == Settings.TakeId)?.Title);
        OnPropertyChanged(nameof(Samples));
        OnPropertyChanged(nameof(HasUnused));
        OnPropertyChanged(nameof(Hint));
        OnPropertyChanged(nameof(SampleText));
        ShowParts();
    }

    /// <summary>After the first parts of a voice arrive, the page opens with the form.</summary>
    private void ShowParts()
    {
        Guide.Show(Parts);
        ShowText();
        bool hasParts = _owner.Character.Voice is not null;
        if (hasParts && !_hadParts)
        {
            IsGuided = !HasOwnText;
        }

        _hadParts = hasParts;
    }

    /// <summary>The user changed the description.</summary>
    internal void ShowText()
    {
        OnPropertyChanged(nameof(GuideText));
        OnPropertyChanged(nameof(HasOwnText));
    }

    private void ChangeParts(VoiceTraits parts)
    {
        _hadParts = true;
        _owner.ChangeVoice(parts, HasOwnText ? null : VoiceWriter.Describe(parts));
        ShowText();
    }

    [RelayCommand]
    private void UseGuide()
    {
        _owner.ChangeVoice(Parts, GuideText);
        ShowText();
    }

    [RelayCommand]
    private void UseStandardText() => SampleText = null;

    [RelayCommand]
    private void UseRainbowPassage() => SampleText = Takes.RainbowPassage;

    private static string DescriptionOf(VoiceTake take) =>
        VoiceSettingsViewModel.Describe(take) is { Length: > 0 } changes ? $"{changes}. {take.Description}" : take.Description;

    private VoiceTake? Find(string? takeId) => _owner.Character.Voices.FirstOrDefault(v => v.Id == takeId);

    private bool CanMake() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanMake), IncludeCancelCommand = true)]
    private Task MakeAsync(CancellationToken cancellationToken) => UseServerAsync("Making a sample.", async () =>
    {
        var sample = new SampleRequest(SampleText, SeedNumber);

        VoiceTake take = await _tools.Maker.MakeAsync(
            _tools.Settings.SpeechServers, _tools.Project, _owner.Character, _owner.PersonaName, sample, ShowStart, cancellationToken);

        _owner.ChangeBeside(c => Takes.Add(c, take));
        Show();
        Play(take.Id);
    });

    /// <summary>Opens the settings of the sample. The same button closes them.</summary>
    [RelayCommand]
    private void Customize(string takeId)
    {
        if (Settings.TakeId == takeId)
        {
            Settings.CloseCommand.Execute(null);
        }
        else if (Find(takeId) is { } take)
        {
            Settings.Open(take, Samples.First(s => s.Id == takeId).Title);
        }
    }

    /// <summary>Says the words with the draft, as the audiobook does. That needs the other model of the speech server.</summary>
    [RelayCommand(CanExecute = nameof(CanMake), IncludeCancelCommand = true)]
    private Task RehearseAsync(CancellationToken cancellationToken) => UseServerAsync("Speaking.", async () =>
    {
        if (Find(Settings.TakeId) is { } sample)
        {
            VoiceSettings settings = Settings.Current;
            VoiceTake take = sample with { Settings = settings };

            // The last rehearsal can still play, and its file gets the new sound.
            StopSound();

            string file = await _tools.Maker.RehearseAsync(
                _tools.Settings.SpeechServers, _tools.Project, _owner.Character.Id, take, SampleText, ShowStart, cancellationToken);

            _heard = (take.Id, settings);
            _tools.Player.Play(file);
        }
    });

    /// <summary>A closed drawer has no button that cancels.</summary>
    private void FollowDraft()
    {
        KeepCommand.NotifyCanExecuteChanged();
        if (!Settings.IsOpen)
        {
            RehearseCommand.Cancel();
        }
    }

    private bool CanKeep() => !IsBusy && Settings.IsOpen && _heard == (Settings.TakeId, Settings.Current);

    /// <summary>Saves the draft as a new sample, with the sound that the user heard.</summary>
    [RelayCommand(CanExecute = nameof(CanKeep))]
    private void Keep()
    {
        if (Find(Settings.TakeId) is { } take)
        {
            AddCopy(() => _tools.Maker.KeepRehearsal(_tools.Project, _owner.Character.Id, take, Settings.Current));
            if (Error is null)
            {
                Settings.CloseCommand.Execute(null);
            }
        }
    }

    private async Task UseServerAsync(string status, Func<Task> work)
    {
        IsBusy = true;
        Error = null;
        Status = status;
        try
        {
            using IDisposable reservation = _tools.Host.Reserve();
            await work();
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            Error = Errors.Describe(ex);
        }
        finally
        {
            Status = null;
            IsBusy = false;
        }
    }

    /// <summary>For the moment that the list opens: each profile can change the voices.</summary>
    [RelayCommand]
    private void ListOthers()
    {
        Others = [.. Takes.Others(_owner.Character, _owner.PersonaName, _page.Characters).Select(o => OtherOf(o.Owner, o.Take))];
        OnPropertyChanged(nameof(Others));
    }

    private OtherVoiceViewModel OtherOf(Character owner, VoiceTake take)
    {
        string name = take.Persona is null ? owner.Name : $"{owner.Name} ({take.Persona})";
        int number = Takes.Of(owner, take.Persona).TakeWhile(t => t.Id != take.Id).Count() + 1;
        return new OtherVoiceViewModel($"{name}, sample {number}", DescriptionOf(take), () => PlayOf(owner.Id, take), () => Copy(owner.Id, take));
    }

    private void Copy(string ownerId, VoiceTake take)
    {
        StopSound();
        AddCopy(() => _tools.Maker.Copy(_tools.Project, ownerId, take, _owner.Character, _owner.PersonaName));
    }

    private void AddCopy(Func<VoiceTake> make)
    {
        Error = null;
        try
        {
            VoiceTake copy = make();
            _owner.ChangeBeside(c => Takes.Add(c, copy));
            Show();
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    private void PlayOf(string characterId, VoiceTake take) =>
        _tools.Player.Play(_tools.Audio.TakeFile(_tools.Project, characterId, Takes.SoundOf(take)));

    [RelayCommand]
    private void Play(string takeId)
    {
        if (Find(takeId) is { } take)
        {
            PlayOf(_owner.Character.Id, take);
        }
    }

    [RelayCommand]
    private void StopSound() => _tools.Player.StopSound();

    /// <summary>For a sample with only a small change of the description.</summary>
    [RelayCommand]
    private void UseSeed(int? seed) => Seed = seed?.ToString(CultureInfo.InvariantCulture);

    [RelayCommand]
    private void Use(string takeId)
    {
        _owner.ChangeBeside(c => Takes.Use(c, takeId));
        Show();
    }

    /// <summary>The used sample stays, because it speaks the book.</summary>
    [RelayCommand]
    private async Task DeleteUnusedAsync()
    {
        string[] unused = [.. Samples.Where(s => !s.IsUsed).Select(s => s.Id)];
        string count = unused.Length == 1 ? "1 sample" : $"{unused.Length} samples";
        if (await _dialogs.ConfirmAsync("Delete the unused samples", $"Delete {count} that the audiobook does not use?", "Delete"))
        {
            Error = null;
            foreach (string takeId in unused.TakeWhile(_ => Error is null))
            {
                Delete(takeId);
            }
        }
    }

    [RelayCommand]
    private void Delete(string takeId)
    {
        Error = null;
        StopSound();
        try
        {
            if (Find(takeId) is { } take)
            {
                _tools.Maker.Delete(_tools.Project, _owner.Character.Id, take);
            }

            _owner.ChangeBeside(c => Takes.Remove(c, takeId));
            Show();
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    private void ShowStart() => Status = "Starting the speech server. This takes 1 to 3 minutes, and longer the first time.";
}
