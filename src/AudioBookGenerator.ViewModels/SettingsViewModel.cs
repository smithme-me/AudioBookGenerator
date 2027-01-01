using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Settings;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels;

/// <summary>The settings dialog: the look, the projects, the models and the audio files. A change is saved at once.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    public const double MaxTransparency = 80;

    /// <summary>The place of the speech tab in the dialog.</summary>
    public const int SpeechTab = 2;

    /// <summary>The place of the audio tab in the dialog.</summary>
    public const int AudioTab = 3;

    /// <summary>The Windows default blue: the first color offered when the user turns the OS accent color off.</summary>
    public const string DefaultAccent = "#0078D4";

    private static readonly Dictionary<ModelJob, ThinkingLevel> s_noChoice = [];

    private readonly IAppServices _services;
    private readonly IDialogs _dialogs;
    private readonly LatestRequest _findModels = new();
    private readonly LatestRequest _findServers = new();
    private AppSettings _settings;
    private ProviderViewModel _provider;

    /// <summary>The tab that shows.</summary>
    [ObservableProperty]
    private int _tab;

    [ObservableProperty]
    private string _accentText;

    [ObservableProperty]
    private string? _accentError;

    /// <summary>False during a run, which writes to the present folder.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ChangeLibraryCommand))]
    private bool _canChangeLibrary = true;

    /// <summary>The answer of the last search for models.</summary>
    [ObservableProperty]
    private string? _modelMessage;

    [ObservableProperty]
    private string? _speechMessage;

    internal SettingsViewModel(IAppServices services, IDialogs dialogs)
    {
        _services = services;
        _dialogs = dialogs;
        _settings = services.Settings.Load();
        _accentText = _settings.AccentColor ?? DefaultAccent;
        Models = _settings.ModelName.Length == 0 ? [] : [_settings.ModelName];
        _provider = new ProviderViewModel(_settings.ModelProvider);
        Providers = [_provider];
        Key = new ApiKeyViewModel(() => KeyName, SaveKeyAsync);
        Thinking = [.. Enum.GetValues<ModelJob>().Select(j => new ThinkingViewModel(j, LevelOf(j), SaveThinking))];
        Test = new ModelTestViewModel(new SharedCardModel(services.Data.Model, services.SpeechHost), services.SpeechHost, () => ModelServer);
        Audio = new AudioFormatViewModel(_settings.AudioFormat, new AudioConverter(services.Platform.Programs), SaveFormat);
        DesignServer = new SpeechServerViewModel(SpeechKind.Design, _settings.DesignServer, services.Data, SaveServers, ListServers);
        CloneServer = new SpeechServerViewModel(SpeechKind.Clone, _settings.CloneServer, services.Data, SaveServers, ListServers);
    }

    /// <summary>In the order of <see cref="AppTheme"/>, so <see cref="ThemeIndex"/> is the enum value.</summary>
    public IReadOnlyList<string> Themes { get; } = ["System", "Light", "Dark"];

    public IReadOnlyList<string> AccentSwatches { get; } =
        ["#0078D4", "#0063B1", "#8764B8", "#C239B3", "#E74856", "#CA5010", "#498205", "#038387", "#567C73", "#69797E"];

    public int ThemeIndex
    {
        get => (int)_settings.Theme;
        set
        {
            AppTheme theme = Enum.IsDefined((AppTheme)value) ? (AppTheme)value : AppTheme.System;
            if (theme != _settings.Theme)
            {
                Save(_settings with { Theme = theme });
                OnPropertyChanged();
                OnPropertyChanged(nameof(PrefersDarkTheme));
            }
        }
    }

    /// <summary>Null follows the OS light or dark setting.</summary>
    public bool? PrefersDarkTheme => _settings.Theme switch
    {
        AppTheme.Light => false,
        AppTheme.Dark => true,
        _ => null,
    };

    /// <summary>Percent, from 0 (solid) to <see cref="MaxTransparency"/>.</summary>
    public int Transparency
    {
        get => Math.Clamp(_settings.Transparency, 0, (int)MaxTransparency);
        set
        {
            int transparency = Math.Clamp(value, 0, (int)MaxTransparency);
            if (transparency != _settings.Transparency)
            {
                Save(_settings with { Transparency = transparency });
                OnPropertyChanged();
            }
        }
    }

    /// <summary>The <c>#RRGGBB</c> color in place of the OS accent color; null uses the OS color.</summary>
    public string? AccentColor => Accents.Normalize(_settings.AccentColor);

    public bool UseSystemAccent
    {
        get => AccentColor is null;
        set
        {
            if (value != UseSystemAccent)
            {
                SetAccent(value ? null : Accents.Normalize(AccentText) ?? DefaultAccent);
            }
        }
    }

    /// <summary>Takes the typed color once it is a whole color; until then the old one stays.</summary>
    partial void OnAccentTextChanged(string value)
    {
        string? color = Accents.Normalize(value);
        AccentError = color is null ? "Type a color such as #0078D4." : null;
        if (color is not null && !UseSystemAccent)
        {
            SetAccent(color);
        }
    }

    [RelayCommand]
    private void PickAccent(string? color)
    {
        if (Accents.Normalize(color) is { } normalized)
        {
            AccentText = normalized;
            SetAccent(normalized);
        }
    }

    public string LibraryFolder => _settings.Library;

    public ObservableCollection<ProviderViewModel> Providers { get; }

    /// <summary>The list control sends null while its rows change; that is no choice of the user.</summary>
    [AllowNull]
    public ProviderViewModel Provider
    {
        get => _provider;
        set
        {
            if (value is not null && value != _provider)
            {
                ChangeProvider(value);
            }
        }
    }

    /// <summary>Where the text of the books goes.</summary>
    public string ModelHint
    {
        get
        {
            return Provider.IsOwnServer
                ? "The text of your books goes to this server."
                : $"The text of your books goes to {Provider.Id}, which can ask money for each request. "
                    + "The key stays in the key store of your computer.";
        }
    }

    internal ModelServer ModelServer
    {
        get
        {
            ModelServer server = new(Provider.Id, ModelAddress, ModelName) { KeyName = KeyName, Thinking = _settings.Thinking ?? s_noChoice };
            return server with { SharesCard = SharesCard && GraphicsCard.CanShare(server, ChosenServers) };
        }
    }

    private string KeyName => KeyNames.Of(_settings.KeyNames, Provider.Id);

    [AllowNull]
    public string ModelAddress
    {
        get => _settings.ModelAddress;
        set
        {
            Change(_settings with { ModelAddress = value?.Trim() ?? "" }, nameof(ModelAddress));
            ShowSharing();
        }
    }

    /// <summary>Ollama and the speech servers of the app take turns on the graphics card.</summary>
    public bool SharesCard
    {
        get => _settings.SharesCard;
        set => Change(_settings with { SharesCard = value }, nameof(SharesCard));
    }

    /// <summary>Only for the Ollama that its own command controls.</summary>
    public bool CanShareCard => GraphicsCard.HasLocalOllama(Provider.Id, ModelAddress);

    /// <summary>Null when it does not help.</summary>
    public string? AddressHint
    {
        get
        {
            return Provider.Id == ModelProvider.Ollama && !CanShareCard
                ? "If Ollama runs on this computer, leave the address empty. The app can then free the graphics card for the speech servers."
                : null;
        }
    }

    /// <summary>One of <see cref="Models"/>, or a name that the user typed, also when the server is off.</summary>
    [AllowNull]
    public string ModelName
    {
        get => _settings.ModelName;
        set => Change(_settings with { ModelName = value?.Trim() ?? _settings.ModelName }, nameof(ModelName));
    }

    /// <summary>A row for each job of the text model.</summary>
    public IReadOnlyList<ThinkingViewModel> Thinking { get; }

    /// <summary>For the provider that shows.</summary>
    public ApiKeyViewModel Key { get; }

    public ModelTestViewModel Test { get; }

    /// <summary>Makes the voices.</summary>
    public SpeechServerViewModel DesignServer { get; }

    /// <summary>Speaks the book.</summary>
    public SpeechServerViewModel CloneServer { get; }

    /// <summary>The files that the app makes.</summary>
    public AudioFormatViewModel Audio { get; }

    internal SpeechServers SpeechServers => ChosenServers with { TextModel = ModelServer.SharesCard ? ModelName : null };

    private SpeechServers ChosenServers => new(DesignServer.Server, CloneServer.Server);

    /// <summary>The project that opens at the next start.</summary>
    public string? LastProject
    {
        get => _settings.LastProject;
        set => Change(_settings with { LastProject = value }, nameof(LastProject));
    }

    public ObservableCollection<string> Models { get; }

    /// <summary>For the start of the dialog.</summary>
    [RelayCommand]
    private async Task ListProvidersAsync()
    {
        try
        {
            ProviderViewModel.Fill(Providers, await _services.Data.Model.GetProvidersAsync(_settings.KeyNames, CancellationToken.None));
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            ModelMessage = Errors.Describe(ex);
            return;
        }

        await ListModelsAsync();
    }

    /// <summary>Also picks a model when there is none. A choice of the user stays, also when the server does not have it.</summary>
    [RelayCommand]
    private async Task FindModelsAsync()
    {
        await ListModelsAsync();
        if (ModelName.Length == 0)
        {
            ModelName = Models.FirstOrDefault("");
        }
    }

    [RelayCommand]
    private async Task ListModelsAsync()
    {
        if (await GetModelsAsync() is { } found)
        {
            bool isGone = ModelName.Length > 0 && !found.Contains(ModelName);
            ShowModels(isGone ? [ModelName, .. found] : found, ModelName);
            ModelMessage = isGone ? $"{NameOfServer} does not have {ModelName}. Choose another model." : ModelMessage;
        }
    }

    private async Task<bool> SaveKeyAsync(string name, string key)
    {
        ProviderViewModel provider = Provider;
        if (await ApiKeyViewModel.StoreAsync(_services.Data.Model, provider.Id, name, key) is { } problem)
        {
            ModelMessage = problem;
            return false;
        }

        Save(_settings with { KeyNames = KeyNames.With(_settings.KeyNames, provider.Id, name) });
        provider.HasKey = true;
        await ListModelsAsync();
        return true;
    }

    private ThinkingLevel LevelOf(ModelJob job) => _settings.Thinking?.GetValueOrDefault(job) ?? ThinkingLevel.ModelDefault;

    private void SaveThinking() => Save(_settings with { Thinking = Thinking.ToDictionary(t => t.Job, t => t.Level) });

    private void ShowSharing()
    {
        OnPropertyChanged(nameof(CanShareCard));
        OnPropertyChanged(nameof(AddressHint));
    }

    private string NameOfServer => Provider.IsOwnServer ? "The server" : Provider.Id;

    private void ChangeProvider(ProviderViewModel provider)
    {
        Dictionary<string, string> others = new(_settings.OtherModels ?? new Dictionary<string, string>()) { [_provider.Id] = ModelName };
        string model = others.GetValueOrDefault(provider.Id, "");
        others.Remove(provider.Id);
        _provider = provider;
        Key.Close();
        Save(_settings with { ModelProvider = provider.Id, OtherModels = others });
        ShowModels([], model);
        OnPropertyChanged(nameof(Provider));
        OnPropertyChanged(nameof(ModelHint));
        ShowSharing();
        ListModelsCommand.Execute(null);
    }

    /// <summary>Null when the server does not answer, or when a newer request started.</summary>
    private async Task<IReadOnlyList<string>?> GetModelsAsync()
    {
        Func<bool> isLatest = _findModels.Start();
        ModelMessage = Provider.Missing;
        if (ModelMessage is not null)
        {
            return null;
        }

        try
        {
            IReadOnlyList<string> found = await _services.Data.Model.GetModelsAsync(Provider.Id, ModelAddress, KeyName, CancellationToken.None);
            if (isLatest())
            {
                ModelMessage = found.Count == 0 ? $"{NameOfServer} has no models." : $"{NameOfServer} works. It has {found.Count} models.";
                return found;
            }
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            ModelMessage = isLatest() ? Errors.Describe(ex) : ModelMessage;
        }

        return null;
    }

    /// <summary>The chosen row never leaves the list: the list control would lose its selection, and not take the same name again.</summary>
    private void ShowModels(IReadOnlyList<string> models, string chosen)
    {
        if (chosen.Length > 0 && !Models.Contains(chosen))
        {
            Models.Add(chosen);
        }

        ModelName = chosen;
        foreach (string other in Models.Where(m => m != chosen).ToList())
        {
            Models.Remove(other);
        }

        string[] rows = [.. models.Distinct()];
        for (int i = 0; i < rows.Length; i++)
        {
            if (rows[i] != chosen)
            {
                Models.Insert(i, rows[i]);
            }
        }
    }

    /// <summary>Only when the user looks at the servers: the question can start WSL.</summary>
    partial void OnTabChanged(int value)
    {
        if (value == AudioTab)
        {
            Audio.LookCommand.Execute(null);
        }

        if (value == SpeechTab)
        {
            if (DesignServer.UsesManager || CloneServer.UsesManager)
            {
                ListServersCommand.Execute(null);
            }

            DesignServer.ListProvidersCommand.Execute(null);
            CloneServer.ListProvidersCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task ListServersAsync()
    {
        Func<bool> isLatest = _findServers.Start();
        SpeechMessage = "Reading the list of TTS.ServerManager.";
        try
        {
            IReadOnlyList<ListedServer> servers = await _services.Data.Servers.GetServersAsync(CancellationToken.None);
            if (isLatest())
            {
                SpeechMessage = null;
                DesignServer.Show(servers);
                CloneServer.Show(servers);
            }
        }
        catch (DataException ex)
        {
            SpeechMessage = isLatest() ? ex.Message : SpeechMessage;
        }
    }

    /// <summary>Runs while the other app runs, so a second click can bring its window back.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task OpenServerManagerAsync()
    {
        try
        {
            await _services.Data.Servers.OpenAsync(CancellationToken.None);
        }
        catch (DataException ex)
        {
            SpeechMessage = ex.Message;
        }
    }

    /// <summary>Gives the memory of the graphics card back, for example for a game.</summary>
    [RelayCommand]
    private async Task StopSpeechServersAsync()
    {
        SpeechMessage = null;
        try
        {
            using IDisposable reservation = _services.SpeechHost.Reserve();
            bool isRunning = _services.SpeechHost.IsRunning;
            await _services.SpeechHost.StopAsync();
            SpeechMessage = isRunning ? "The speech server stopped." : "The app has started no speech server.";
        }
        catch (DataException ex)
        {
            SpeechMessage = ex.Message;
        }
    }

    private void ListServers() => ListServersCommand.Execute(null);

    private void SaveFormat() => Save(_settings with { AudioFormat = Audio.Format });

    private void SaveServers() => Save(_settings with { DesignServer = DesignServer.Server, CloneServer = CloneServer.Server });

    [RelayCommand(CanExecute = nameof(CanChangeLibrary))]
    private async Task ChangeLibraryAsync()
    {
        if (await _dialogs.PickFolderAsync("Folder for the projects") is { } folder)
        {
            Change(_settings with { LibraryFolder = folder }, nameof(LibraryFolder));
        }
    }

    [RelayCommand]
    private void OpenLogs() => _dialogs.OpenFolder(_services.Paths.LogsDirectory);

    private void SetAccent(string? color)
    {
        if (color == AccentColor)
        {
            return;
        }

        Save(_settings with { AccentColor = color });
        OnPropertyChanged(nameof(AccentColor));
        OnPropertyChanged(nameof(UseSystemAccent));
    }

    private void Change(AppSettings settings, string property)
    {
        if (settings != _settings)
        {
            Save(settings);
            OnPropertyChanged(property);
        }
    }

    private void Save(AppSettings settings)
    {
        _settings = settings;
        try
        {
            _services.Settings.Save(settings);
        }
        catch (Exception ex) when (Errors.IsFileError(ex))
        {
            _services.Platform.ErrorLog.Write("Save settings", ex);
        }
    }
}
