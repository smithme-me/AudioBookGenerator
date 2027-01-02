using System.ComponentModel;
using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Books;
using AudioBookGenerator.ViewModels.Characters;
using AudioBookGenerator.ViewModels.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>The audiobook: which chapters, and who tells them. The voices are on the profiles of the Characters page.</summary>
public sealed partial class AudioViewModel : ObservableObject
{
    private readonly IAppServices _services;
    private readonly SettingsViewModel _settings;
    private readonly BooksViewModel _books;
    private readonly CharactersViewModel _characters;
    private readonly IDialogs _dialogs;
    private readonly AudiobookMaker _audiobooks;
    private readonly CastFinder _finder;

    /// <summary>The search in a series takes a part of a second, so the page keeps the answer while its books stay the same.</summary>
    private (ChapterViewModel[] Chapters, string[] Lists) _searched = ([], []);

    internal AudioViewModel(
        IAppServices services, SettingsViewModel settings, RunViewModel run, BooksViewModel books, CharactersViewModel characters, IDialogs dialogs)
    {
        _services = services;
        _settings = settings;
        Run = run;
        Run.PropertyChanged += OnRunChanged;
        _books = books;
        _books.Shown += (_, _) => Show();
        _characters = characters;
        _characters.VoicesChanged += (_, _) => ShowGraph();
        _dialogs = dialogs;
        _audiobooks = new AudiobookMaker(services.Data, services.SpeechHost, services.Platform.Programs);
        _finder = new CastFinder(services.Data.Model, services.Data.Projects, TimeProvider.System);
        Narration = new NarrationViewModel(services.Data.Projects, Tree, run);
        Narration.Changed += (_, _) => OnNarratorChanged();
        Rephrases = new RephrasesViewModel(services.Data.Projects);
        Graph = new VoiceGraphViewModel(Tree, characters);
        Graph.PropertyChanged += OnGraphChanged;
    }

    /// <summary>A profile has another voice or tells other chapters.</summary>
    internal event EventHandler? ProjectChanged;

    /// <summary>The user wants the profile of the character with this name.</summary>
    internal event EventHandler<string>? ProfileWanted;

    /// <summary>The user wants the characters with these names in the list of who is in the books.</summary>
    internal event EventHandler<IReadOnlyList<string>>? CastingWanted;

    public RunViewModel Run { get; }

    /// <summary>The same books as on the Books page.</summary>
    public BookTreeViewModel Tree => _books.Tree;

    public NarrationViewModel Narration { get; }

    public RephrasesViewModel Rephrases { get; }

    public VoiceGraphViewModel Graph { get; }

    /// <summary>
    /// True while the page shows. The standard narrator gets its profile at that moment, and the other pages can have changed the
    /// characters since the last one.
    /// </summary>
    internal bool IsOpen
    {
        get;
        set
        {
            field = value;
            Show();
        }
    }

    internal void Open(string? project)
    {
        if (Narration.Project != project)
        {
            Graph.Forget();
        }

        Narration.Project = project;
        Rephrases.Open(project);
    }

    private void Show()
    {
        MakeAudioCommand.NotifyCanExecuteChanged();
        if (IsOpen)
        {
            Narration.Show();
            ShowNarrator();
            Graph.Named = ReadNamed();
            Graph.Show();
        }
    }

    private void ShowNarrator()
    {
        if (Tree.IsEmpty)
        {
            return;
        }

        try
        {
            _characters.EnsureNarrator();
        }
        catch (DataException ex)
        {
            Run.Fail(ex.Message);
        }
    }

    /// <summary>A book without a list of its characters has none here.</summary>
    private IReadOnlyList<NamedCharacter> ReadNamed()
    {
        if (Narration.Project is not { } project)
        {
            return [];
        }

        try
        {
            var books = new List<(BookChapters Book, BookCast Cast)>();
            foreach (BookViewModel row in Tree.Books)
            {
                var book = new BookChapters(row.Book, [.. row.Chapters.Select(c => c.Chapter.Text)]);
                if (_finder.GetSaved(project, book.Book, book.Chapters) is { } cast)
                {
                    books.Add((book, cast));
                }
            }

            ChapterViewModel[] chapters = [.. Tree.Chapters];

            // The user can merge the characters of a list, and its text stays the same.
            string[] lists = [.. books.SelectMany(b => b.Cast.Characters.SelectMany(c => c.Keys.Prepend(c.Name)).Prepend(b.Cast.TextId))];
            bool isSame = chapters.SequenceEqual(_searched.Chapters) && lists.SequenceEqual(_searched.Lists);
            IReadOnlyList<NamedCharacter> named = isSame ? Graph.Named : NamedCharacters.Of(books);
            _searched = (chapters, lists);
            return named;
        }
        catch (DataException ex)
        {
            Run.Fail(ex.Message);
            _searched = ([], []);
            return [];
        }
    }

    private void ShowGraph()
    {
        if (IsOpen)
        {
            Graph.Show();
        }
    }

    private void OnNarratorChanged()
    {
        ProjectChanged?.Invoke(this, EventArgs.Empty);
        Show();
    }

    private bool CanMakeAudio() => !Tree.IsEmpty && Run.IsIdle;

    /// <summary>One audio file for each selected chapter.</summary>
    [RelayCommand(CanExecute = nameof(CanMakeAudio))]
    private async Task MakeAudioAsync()
    {
        IReadOnlyList<BookChapters> books = Tree.GetChecked();
        if (Narration.Project is not { } project || books.Count == 0)
        {
            Run.Fail("Select one or more chapters first.");
            return;
        }

        bool isDone = await Run.AskModelAsync(async (server, cancellationToken) =>
        {
            using IDisposable reservation = _services.SpeechHost.Reserve();
            var results = new List<AudiobookResult>();
            foreach (BookChapters book in books)
            {
                var request = new AudiobookRequest(
                    project, book.Book, book.Chapters, server, _settings.SpeechServers, _settings.Audio.Format);

                results.Add(await _audiobooks.RunAsync(request, Report, cancellationToken));
            }

            return Describe(results);
        });

        if (isDone)
        {
            ProjectChanged?.Invoke(this, EventArgs.Empty);
            await _books.ReloadAsync();
        }
    }

    [RelayCommand]
    private void OpenProfile()
    {
        if (Graph.Card is { } card)
        {
            ProfileWanted?.Invoke(this, card.Lane.Name);
        }
    }

    [RelayCommand]
    private void OpenCasting()
    {
        if (Graph.Card?.NameInBooks is { } name)
        {
            CastingWanted?.Invoke(this, [name]);
        }
    }

    private bool CanAddCharacters() => Graph.GetShownInBooks().Count > 0;

    /// <summary>As the button of the card, for all characters whose lines show.</summary>
    [RelayCommand(CanExecute = nameof(CanAddCharacters))]
    private void AddCharacters() => CastingWanted?.Invoke(this, Graph.GetShownInBooks());

    [RelayCommand]
    private void PlayAudio(ChapterViewModel chapter)
    {
        if (chapter.AudioFile is { } file)
        {
            _dialogs.OpenFile(file);
        }
    }

    private void OnGraphChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VoiceGraphViewModel.AddLabel))
        {
            AddCharactersCommand.NotifyCanExecuteChanged();
        }
    }

    private void OnRunChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RunViewModel.IsIdle))
        {
            MakeAudioCommand.NotifyCanExecuteChanged();
        }
    }

    private void Report(AudiobookProgress progress)
    {
        string step = $"{progress.Step} of {progress.Steps}";

        string status = progress.Stage switch
        {
            AudiobookStage.Script => $"Finding who speaks in {progress.Subject}: chapter {step}.",
            AudiobookStage.Starting => "Starting the speech server. This takes 1 to 3 minutes, and longer the first time.",
            AudiobookStage.Voices => $"Making a voice for {progress.Subject}: {step}.",
            _ => $"Speaking {progress.Subject}: line {step}.",
        };

        Run.Report(status, progress.Step, progress.Steps);
    }

    private static string Describe(IReadOnlyList<AudiobookResult> results)
    {
        int count = results.Sum(r => r.Files.Count);
        string files = count == 1 ? "The chapter has its audio." : $"{count} chapters have their audio.";
        string[] names = [.. results.SelectMany(r => r.NewVoices).Distinct()];
        string voices = names.Length == 0 ? "" : $" New voices: {string.Join(", ", names)}. Hear and change them on the Characters page.";
        string format = results.All(r => r.IsConverted) ? "" : " Some files are WAV, because ffmpeg could not make the type of the settings.";
        return files + voices + format;
    }
}
