using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Audiobooks;
using AudioBookGenerator.ViewModels.Casting;
using AudioBookGenerator.ViewModels.Characters;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The graph of the Audio page: the lines of the voices, the path of the narration, and the selection.</summary>
public sealed class VoiceGraphTests : IAsyncLifetime
{
    private const string Project = "The Lanterns";

    private readonly FakeServices _services = new();
    private readonly MainViewModel _main;

    public VoiceGraphTests() => _main = new MainViewModel(_services, new FakeDialogs());

    private VoiceGraphViewModel Graph => _main.Audio.Graph;

    private IEnumerable<string> Selected => Graph.Rows.OfType<ChapterRowViewModel>().Where(r => r.Chapter.IsChecked).Select(r => r.Title);

    public async ValueTask InitializeAsync()
    {
        _services.Projects.CreateProject(Project);
        ChapterText[] first = [new("One", "Malin left."), new("Two", "The road was empty."), new("Three", "Malin and Joel met.")];
        await _services.Projects.AddBookAsync(Project, "Book 1", first, CancellationToken.None);
        await _services.Projects.AddBookAsync(Project, "Book 2", [new("Four", "Joel slept."), new("Five", "Rain.")], CancellationToken.None);
        var take = new VoiceTake("take", Persona: null, "A voice.", "Hello.", IsUsed: true);
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Malin") with { Voices = [take] });
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Joel"));
        await _main.StartCommand.ExecuteAsync(null);
        _main.Page = 2;
    }

    public ValueTask DisposeAsync()
    {
        _services.Dispose();
        return ValueTask.CompletedTask;
    }

    private void Select(string title, bool isAdded, bool isRange) => Graph.Select(Graph.Rows.Single(r => r.Title == title), isAdded, isRange);

    private void Click(string title) => Select(title, isAdded: false, isRange: false);

    private void Tell(string narrator)
    {
        _main.Audio.Narration.ListCommand.Execute(null);
        _main.Audio.Narration.Choices.Single(c => c.Title == narrator).ChooseCommand.Execute(null);
    }

    private void Show(string speaker, bool isShown) =>
        Graph.Filter.Voiced.Speakers.Concat(Graph.Filter.Voiceless.Speakers).Single(s => s.Lane.Name == speaker).IsShown = isShown;

    private void Toggle(string book) => Graph.Rows.OfType<BookRowViewModel>().Single(r => r.Title == book).ToggleCommand.Execute(null);

    private GraphTrack Track(string title) => Assert.IsType<GraphTrack>(Graph.Rows.Single(r => r.Title == title).Track);

    [Fact]
    public void The_chapters_are_in_the_order_of_the_story_below_their_books()
    {
        Assert.Equal(["Book 1", "One", "Two", "Three", "Book 2", "Four", "Five"], Graph.Rows.Select(r => r.Title));
        Assert.Equal([("Narrator", true), ("Malin", true), ("Joel", false)], Graph.Filter.GetShown().Select(l => (l.Name, l.HasVoice)));
    }

    [Fact]
    public void The_line_of_a_character_goes_from_its_first_chapter_to_its_last()
    {
        Assert.Equal(new LaneMark(1, ComesFromAbove: false, GoesOnBelow: false, IsHere: false), Track("Book 1").Marks[1]);
        Assert.Equal(new LaneMark(1, ComesFromAbove: false, GoesOnBelow: true, IsHere: true), Track("One").Marks[1]);
        Assert.Equal(new LaneMark(1, ComesFromAbove: true, GoesOnBelow: true, IsHere: false), Track("Two").Marks[1]);
        Assert.Equal(new LaneMark(1, ComesFromAbove: true, GoesOnBelow: false, IsHere: true), Track("Three").Marks[1]);
        Assert.Equal(new LaneMark(0, ComesFromAbove: true, GoesOnBelow: false, IsHere: false), Track("Five").Marks[0]);
    }

    [Fact]
    public void The_path_goes_to_the_character_that_tells_and_back_to_the_narrator()
    {
        Click("Three");
        Tell("Malin");

        Assert.Equal((null, null, null), PathOf("Book 1"));
        Assert.Equal((null, 0, 0), PathOf("One"));
        Assert.Equal((0, 0, 1), PathOf("Two"));
        Assert.Equal((0, 1, 1), PathOf("Three"));
        Assert.Equal((1, 1, 0), PathOf("Book 2"));
        Assert.Equal((0, 0, null), PathOf("Five"));
        Assert.False(Track("Book 2").IsChapter);
        Assert.True(Track("Three").IsChapter);

        (int? Above, int? Lane, int? Below) PathOf(string title) => (Track(title).Above, Track(title).Lane, Track(title).Below);
    }

    [Fact]
    public void A_character_without_a_voice_gets_a_color_while_it_tells_a_chapter()
    {
        Assert.False(LaneOf("Joel").IsInUse);
        Show("Joel", isShown: false);
        Click("Two");

        Tell("Joel");

        Assert.Equal((false, true), (LaneOf("Joel").HasVoice, LaneOf("Joel").IsInUse));
        Assert.Equal(LaneOf("Joel").Number, Track("Two").Lane);
        Assert.Contains("Told by Joel", Graph.Rows.OfType<ChapterRowViewModel>().Single(r => r.Title == "Two").Tip, StringComparison.Ordinal);

        Tell("Narrator");
        Assert.False(LaneOf("Joel").IsInUse);

        LaneViewModel LaneOf(string name) => Graph.Filter.GetShown().Single(l => l.Name == name);
    }

    [Fact]
    public async Task A_new_voice_changes_its_line_and_the_rows_stay()
    {
        GraphRowViewModel[] before = [.. Graph.Rows];
        CharacterViewModel joel = _main.Characters.Rows.Single(r => r.Name == "Joel");

        await joel.Voice.MakeCommand.ExecuteAsync(null);

        Assert.Contains(Graph.Filter.GetShown(), l => l is { Name: "Joel", HasVoice: true });
        Assert.Equal(before, Graph.Rows);
        Assert.Equal([0, 1, 2], Track("One").Lanes.Select(l => l.Number));
    }

    [Fact]
    public void The_tip_names_the_other_voices_of_the_chapter()
    {
        string[] tips = [.. Graph.Rows.OfType<ChapterRowViewModel>().Take(3).Select(r => r.Tip)];

        string both = "Told by Narrator\nAlso in the chapter: Malin\nWithout a voice: Joel";
        Assert.Equal(["Told by Narrator\nAlso in the chapter: Malin", "Told by Narrator", both], tips);
    }

    [Fact]
    public void A_click_selects_one_chapter_and_a_key_adds_one_or_takes_it_out()
    {
        Click("Two");
        Assert.Equal(["Two"], Selected);

        Select("Four", isAdded: true, isRange: false);
        Assert.Equal(["Two", "Four"], Selected);

        Select("Two", isAdded: true, isRange: false);
        Assert.Equal(["Four"], Selected);

        Click("Five");
        Assert.Equal(["Five"], Selected);
    }

    [Fact]
    public void A_click_on_a_selected_row_takes_only_this_row_out()
    {
        Click("Book 1");
        Click("Two");
        Assert.Equal(["One", "Three"], Selected);

        Click("Two");
        Assert.Equal(["Two"], Selected);

        Click("Two");
        Assert.Empty(Selected);

        Click("Book 2");
        Click("Book 2");
        Assert.Empty(Selected);
    }

    [Fact]
    public void A_closed_book_hides_its_chapters_and_stands_for_them_in_the_graph()
    {
        Click("Three");
        Tell("Malin");

        Toggle("Book 1");

        Assert.Equal(["Book 1", "Book 2", "Four", "Five"], Graph.Rows.Select(r => r.Title));
        Assert.Equal((1, false), (Track("Book 1").Lane, Track("Book 1").IsChapter));
        Assert.Equal(new LaneMark(1, ComesFromAbove: false, GoesOnBelow: false, IsHere: true), Track("Book 1").Marks[1]);
        Assert.Equal(new LaneMark(0, ComesFromAbove: false, GoesOnBelow: true, IsHere: false), Track("Book 1").Marks[0]);
        Assert.Equal((1, 0), (Track("Book 2").Lane, Track("Book 2").Below));

        Toggle("Book 1");
        Assert.Equal(7, Graph.Rows.Count);
        Assert.Null(Track("Book 1").Lane);
    }

    [Fact]
    public void A_closed_book_keeps_its_selection_and_is_a_part_of_a_range()
    {
        Click("Three");
        Toggle("Book 2");
        Assert.Equal(["Three"], _main.Books.Tree.Chapters.Where(c => c.IsChecked).Select(c => c.Title));

        Select("Book 2", isAdded: false, isRange: true);

        Assert.Equal(["Three", "Four", "Five"], _main.Books.Tree.Chapters.Where(c => c.IsChecked).Select(c => c.Title));
    }

    [Fact]
    public async Task A_book_stays_closed_after_a_refresh_and_no_row_is_the_start_after_the_user_opens_it()
    {
        Assert.Equal(["One"], Graph.Rows.Where(Graph.IsStart).Select(r => r.Title));
        Toggle("Book 1");

        await _main.RefreshCommand.ExecuteAsync(null);
        Assert.Equal("Book 2", Graph.Rows[1].Title);

        Toggle("Book 1");
        Assert.DoesNotContain(Graph.Rows, Graph.IsStart);
    }

    [Fact]
    public void A_range_goes_from_the_last_click_in_both_directions_and_across_books()
    {
        Click("Three");
        Select("Four", isAdded: false, isRange: true);
        Assert.Equal(["Three", "Four"], Selected);

        Select("One", isAdded: false, isRange: true);
        Assert.Equal(["One", "Two", "Three"], Selected);

        Select("Three", isAdded: false, isRange: true);
        Assert.Equal(["Three"], Selected);

        Select("Five", isAdded: true, isRange: false);
        Assert.Equal(["Three", "Five"], Selected);
    }

    [Fact]
    public void A_click_on_a_book_selects_its_chapters()
    {
        Click("Book 2");
        Assert.Equal(["Four", "Five"], Selected);

        Select("Book 1", isAdded: true, isRange: false);
        Assert.Equal(5, Selected.Count());

        Select("Book 2", isAdded: true, isRange: false);
        Assert.Equal(["One", "Two", "Three"], Selected);
    }

    [Fact]
    public void A_menu_keeps_a_selection_that_has_its_row()
    {
        Click("Book 2");

        Graph.SelectForMenu(Graph.Rows.Single(r => r.Title == "Five"));
        Assert.Equal(["Four", "Five"], Selected);

        Graph.SelectForMenu(Graph.Rows.Single(r => r.Title == "One"));
        Assert.Equal(["One"], Selected);
    }

    [Fact]
    public void A_hidden_speaker_has_no_line_and_the_others_keep_their_numbers()
    {
        Assert.Equal("All speakers", Graph.Filter.Label);

        Show("Narrator", isShown: false);

        Assert.Equal(["Malin", "Joel"], Graph.Filter.GetShown().Select(l => l.Name));
        Assert.Equal([1, 2], Track("One").Lanes.Select(l => l.Number));
        Assert.Equal("2 of 3 speakers", Graph.Filter.Label);

        Show("Malin", isShown: false);
        Graph.Filter.Voiceless.IsChecked = false;
        Assert.Empty(Track("One").Lanes);

        Graph.Filter.ShowAllCommand.Execute(null);
        Assert.Equal([0, 1, 2], Track("One").Lanes.Select(l => l.Number));
    }

    [Fact]
    public void The_path_has_a_gap_where_the_narrator_is_hidden()
    {
        Click("Three");
        Tell("Malin");

        Show("Malin", isShown: false);

        Assert.Equal([0, 0, null, null, 0, 0], Graph.Rows.Skip(1).Select(r => r.Track?.Lane));
        Assert.Null(Track("Two").Below);
        Assert.Null(Track("Four").Above);
        Assert.Contains("Told by Malin", Graph.Rows.OfType<ChapterRowViewModel>().Single(r => r.Title == "Three").Tip, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_filter_stays_after_a_refresh_and_ends_with_the_project()
    {
        Show("Malin", isShown: false);

        _main.Page = 0;
        _main.Page = 2;
        await _main.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(["Narrator", "Joel"], Graph.Filter.GetShown().Select(l => l.Name));

        _services.Projects.CreateProject("Empty");
        await _main.RefreshCommand.ExecuteAsync(null);
        _main.SelectedProject = "Empty";
        _main.SelectedProject = Project;
        Assert.Equal(["Narrator", "Malin", "Joel"], Graph.Filter.GetShown().Select(l => l.Name));
    }

    [Fact]
    public async Task An_empty_project_has_no_rows()
    {
        _services.Projects.CreateProject("Empty");
        await _main.RefreshCommand.ExecuteAsync(null);

        _main.SelectedProject = "Empty";

        Assert.Empty(Graph.Rows);
        Assert.Equal(["Narrator"], Graph.Filter.GetShown().Select(l => l.Name));
    }

    /// <summary>A third book that names Kell 2 times, and Joel and Bea once, with its list of characters.</summary>
    private async Task FindAsync()
    {
        await _services.Projects.AddBookAsync(Project, "Book 3", [new("Six", "So Kell met Bea, and Kell met Joel.")], CancellationToken.None);
        string[] words = ["Kell", "Bea", "Joel"];
        IEnumerable<string> names = words.Select(n => $$"""{"word":"{{n}}","kind":"person","fullName":""}""");
        _services.Model.Answer = _ => $$"""{"names":[{{string.Join(",", names)}}]}""";
        _main.Settings.ModelName = "qwen";
        await _main.FindCharactersCommand.ExecuteAsync(["Book 3"]);
        await _main.Characters.Casting.FindCommand.ExecuteAsync(null);
        await _main.RefreshCommand.ExecuteAsync(null);
        _main.Page = 2;
    }

    private SpeakerCardViewModel Open(string speaker)
    {
        Graph.OpenCard(Graph.Filter.GetShown().Single(l => l.Name == speaker));
        return Assert.IsType<SpeakerCardViewModel>(Graph.Card);
    }

    [Fact]
    public async Task The_characters_that_only_a_book_names_have_lines_too()
    {
        await FindAsync();

        Assert.Equal(["Narrator", "Malin", "Kell", "Joel", "Bea"], Graph.Filter.GetShown().Select(l => l.Name).OrderBy(n => n == "Bea"));
        Assert.Equal(5, Graph.LaneCount);
        LaneMark kell = Track("Six").Marks[Track("Six").Lanes.ToList().FindIndex(l => l.Name == "Kell")];
        Assert.True(kell.IsHere);
    }

    [Fact]
    public async Task A_card_tells_about_the_speaker()
    {
        await FindAsync();

        SpeakerCardViewModel kell = Open("Kell");
        Assert.Equal(("No profile and no voice yet", "In 1 of 6 chapters\nNamed 2 times in the books"), (kell.Voice, kell.Facts));
        Assert.Equal((false, true), (kell.HasProfile, kell.IsInBooks));

        SpeakerCardViewModel joel = Open("Joel");
        Assert.Equal(("No voice yet", "In 3 of 6 chapters\nNamed 1 time in the books"), (joel.Voice, joel.Facts));
        Assert.Equal((true, true), (joel.HasProfile, joel.IsInBooks));

        SpeakerCardViewModel narrator = Open("Narrator");
        Assert.Equal(("Has a voice", "Tells 6 of 6 chapters"), (narrator.Voice, narrator.Facts));
        Assert.Equal((true, false), (narrator.HasProfile, narrator.IsInBooks));

        Graph.CloseCard();
        Assert.Null(Graph.Card);
    }

    [Fact]
    public void A_card_opens_the_profile_also_when_a_search_hides_it()
    {
        _main.Characters.FilterText = "Malin";
        Open("Joel");

        _main.Audio.OpenProfileCommand.Execute(null);

        Assert.Equal((1, "Joel"), (_main.Page, _main.Characters.Selected?.Name));
    }

    [Fact]
    public async Task A_card_opens_the_list_from_the_books_at_the_character()
    {
        await FindAsync();
        CastingViewModel casting = _main.Characters.Casting;
        casting.Choose(["Book 1"]);
        Open("Kell");

        _main.Audio.OpenCastingCommand.Execute(null);

        Assert.Equal((1, true), (_main.Page, _main.Characters.IsCasting));
        Assert.Equal("Kell", casting.Cast.Selected?.Name);
        Assert.True(casting.Cast.Rows.Count > 1);
        Assert.Equal(["Kell"], casting.Cast.Rows.Where(r => r.IsChecked).Select(r => r.Name));
    }

    [Fact]
    public async Task The_button_of_the_toolbar_checks_the_characters_of_the_graph_in_the_list_from_the_books()
    {
        Assert.False(_main.Audio.AddCharactersCommand.CanExecute(null));
        await FindAsync();
        CastingViewModel casting = _main.Characters.Casting;
        casting.Choose(["Book 1"]);
        Show("Bea", isShown: false);
        Assert.Equal("Add characters", Graph.AddLabel);

        _main.Audio.AddCharactersCommand.Execute(null);

        Assert.Equal((1, true), (_main.Page, _main.Characters.IsCasting));
        Assert.Equal(["Joel", "Kell"], casting.Cast.Rows.Where(r => r.IsChecked).Select(r => r.Name).Order(StringComparer.Ordinal));
        Assert.Null(casting.Cast.Selected);
    }

    [Fact]
    public async Task The_button_of_the_toolbar_follows_the_filter()
    {
        await FindAsync();
        Graph.Filter.Voiceless.IsChecked = false;
        Assert.False(_main.Audio.AddCharactersCommand.CanExecute(null));

        Show("Kell", isShown: true);

        Assert.True(_main.Audio.AddCharactersCommand.CanExecute(null));
        Assert.Equal("Add character", Graph.AddLabel);
    }

    [Fact]
    public void A_damaged_list_of_a_book_gives_a_message_and_no_crash()
    {
        _main.Page = 0;
        _services.Projects.CastError = new DataException("The characters of the book could not be read.", innerException: null);

        _main.Page = 2;

        Assert.Contains("could not be read", _main.Run.Error, StringComparison.Ordinal);
        Assert.Equal(["Narrator", "Malin", "Joel"], Graph.Filter.GetShown().Select(l => l.Name));
    }

    [Fact]
    public async Task The_lines_from_the_books_come_back_after_a_damaged_list()
    {
        await FindAsync();
        _services.Projects.CastError = new DataException("Damaged.", innerException: null);
        _main.Page = 0;
        _main.Page = 2;
        Assert.Equal(3, Graph.LaneCount);

        _services.Projects.CastError = null;
        _main.Page = 0;
        _main.Page = 2;

        Assert.Equal(5, Graph.LaneCount);
    }
}
