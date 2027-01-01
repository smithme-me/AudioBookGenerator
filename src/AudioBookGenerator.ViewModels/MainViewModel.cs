using System.Collections.ObjectModel;
using System.ComponentModel;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Audiobooks;
using AudioBookGenerator.ViewModels.Books;
using AudioBookGenerator.ViewModels.Casting;
using AudioBookGenerator.ViewModels.Characters;
using AudioBookGenerator.ViewModels.Interfaces;
using AudioBookGenerator.ViewModels.Timeline;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels;

/// <summary>The main window: the projects, the pages of the selected project, and the way to the settings.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private const int BooksPage = 0;
    private const int CharactersPage = 1;
    private const int AudioPage = 2;

    private readonly IAppServices _services;
    private readonly IDialogs _dialogs;
    private readonly ProjectTimeline _timeline;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProject), nameof(HasNoProject))]
    [NotifyCanExecuteChangedFor(nameof(DeleteProjectCommand), nameof(OpenFolderCommand))]
    private string? _selectedProject;

    /// <summary>The page that shows: 0 for the books, 1 for the characters, 2 for the audio.</summary>
    [ObservableProperty]
    private int _page;

    [ObservableProperty]
    private string? _error;

    public MainViewModel(IAppServices services, IDialogs dialogs)
    {
        _services = services;
        _dialogs = dialogs;
        Settings = new SettingsViewModel(services, dialogs);
        Run = new RunViewModel(Settings);
        Run.PropertyChanged += OnRunChanged;
        _timeline = new ProjectTimeline(services.Data.Projects);
        var maker = new VoiceMaker(services.Data, services.SpeechHost);

        var voices = new VoiceTools(
            "", maker, services.SpeechHost, services.Data.Audio, services.Data.Recordings, services.Platform.Player, Settings);

        var casting = new CastingViewModel(services, dialogs, Run);
        casting.ProjectChanged += (_, _) => ReloadPages();
        Characters = new CharactersViewModel(services, _timeline, voices, casting, dialogs);
        Books = new BooksViewModel(services, Run, dialogs);
        Books.ProjectChanged += (_, _) =>
        {
            ReloadPages();
            Characters.ReloadCasting();
        };
        Books.CharactersWanted += (_, books) => FindCharactersCommand.Execute(books);
        Audio = new AudioViewModel(services, Settings, Run, Books, Characters, dialogs);
        Audio.ProjectChanged += (_, _) => ReloadPages();
        Audio.ProfileWanted += (_, name) =>
        {
            Page = CharactersPage;
            Characters.ShowProfileOf(name);
        };
        Audio.CastingWanted += (_, names) => AddCharactersCommand.Execute(names);
        Settings.PropertyChanged += OnSettingsChanged;
    }

    public SettingsViewModel Settings { get; }

    public RunViewModel Run { get; }

    public CharactersViewModel Characters { get; }

    public BooksViewModel Books { get; }

    public AudioViewModel Audio { get; }

    public ObservableCollection<string> Projects { get; } = [];

    public bool HasProject => SelectedProject is not null;

    public bool HasNoProject => !HasProject;

    /// <summary>A run belongs to its project, so the project stays until the run ends.</summary>
    public bool CanSwitch => Run.IsIdle;

    /// <summary>True when the app started something that it must stop with <see cref="ShutDownAsync"/>.</summary>
    public bool MustShutDown => _services.SpeechHost.MustLeave;

    public Task ShutDownAsync() => _services.SpeechHost.LeaveAsync();

    /// <summary>From the books with these titles to the choice of their characters.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task FindCharactersAsync(IReadOnlyList<string> books)
    {
        Page = CharactersPage;
        await Characters.ShowCastingOfAsync(books);
    }

    /// <summary>To these characters in the list of who is in the books.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task AddCharactersAsync(IReadOnlyList<string> names)
    {
        Page = CharactersPage;
        await Characters.ShowCastingOfNamesAsync(names);
    }

    [RelayCommand]
    private Task StartAsync() => ShowProjectsAsync(Settings.LastProject);

    [RelayCommand(CanExecute = nameof(CanSwitch))]
    private Task RefreshAsync() => ShowProjectsAsync(SelectedProject);

    [RelayCommand]
    private Task OpenSettingsAsync()
    {
        Settings.Tab = 0;
        Settings.ListProvidersCommand.Execute(null);
        return _dialogs.ShowSettingsAsync(Settings);
    }

    [RelayCommand(CanExecute = nameof(CanSwitch))]
    private async Task AddProjectAsync()
    {
        if (await _dialogs.AskTextAsync("New project", "Name of the book, the series or the cast", "", "Create") is not { } name)
        {
            return;
        }

        try
        {
            string project = _services.Data.Projects.CreateProject(name);
            Page = BooksPage;
            await ShowProjectsAsync(project);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    private bool CanDeleteProject() => HasProject && CanSwitch;

    [RelayCommand(CanExecute = nameof(CanDeleteProject))]
    private async Task DeleteProjectAsync()
    {
        if (SelectedProject is not { } project)
        {
            return;
        }

        string question = $"Delete {project}? This deletes its folder, with all books, characters and other files in it.";
        if (!await _dialogs.ConfirmAsync("Delete project", question, "Delete"))
        {
            return;
        }

        try
        {
            _services.Data.Projects.DeleteProject(project);
            _services.Data.Audio.DeleteLines(project, book: null);
            await ShowProjectsAsync(selected: null);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(HasProject))]
    private void OpenFolder()
    {
        if (SelectedProject is { } project)
        {
            _dialogs.OpenFolder(_services.Data.Projects.FolderOf(project));
        }
    }

    partial void OnPageChanged(int value) => Audio.IsOpen = value == AudioPage;

    partial void OnSelectedProjectChanged(string? value) => OpenProjectCommand.Execute(value);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task OpenProjectAsync(string? project)
    {
        if (project is not null)
        {
            Settings.LastProject = project;
        }

        LoadStory(project);
        Audio.Open(project);
        Characters.Open(project);
        await Books.OpenAsync(project);
    }

    private void ReloadPages()
    {
        LoadStory(SelectedProject);
        Characters.Reload();
    }

    private void LoadStory(string? project)
    {
        try
        {
            _timeline.Load(project);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    private async Task ShowProjectsAsync(string? selected)
    {
        Error = null;
        try
        {
            IReadOnlyList<string> projects = _services.Data.Projects.GetProjects();
            string? before = SelectedProject;

            // The list of the window selects nothing when its project leaves, also for a moment. The pages would then forget their state.
            TreeNodes.Show(Projects, [.. projects.Select(p => Projects.FirstOrDefault(known => known == p) ?? p)]);

            SelectedProject = projects.FirstOrDefault(p => p == selected) ?? (projects.Count > 0 ? projects[0] : null);

            // The same project does not raise a change, and its files can be different.
            if (SelectedProject == before)
            {
                await OpenProjectAsync(SelectedProject);
            }
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    private void OnRunChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RunViewModel.IsIdle))
        {
            OnPropertyChanged(nameof(CanSwitch));
            Settings.CanChangeLibrary = CanSwitch;
            RefreshCommand.NotifyCanExecuteChanged();
            AddProjectCommand.NotifyCanExecuteChanged();
            DeleteProjectCommand.NotifyCanExecuteChanged();
        }
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.LibraryFolder))
        {
            RefreshCommand.Execute(null);
        }
    }
}
