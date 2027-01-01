using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Casting;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The way from an imported book to character profiles.</summary>
public sealed class CastingTests : IDisposable
{
    private const string Project = "The Lanterns";

    // A name counts only inside a sentence, where the capital letter says something.
    private static readonly ChapterText[] s_chapters = [new("Chapter 1", FakeLanguageModel.Quote + ". So Malin left."), SampleBook.Chapters[1]];

    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly MainViewModel _main;

    public CastingTests()
    {
        _services.Projects.CreateProject(Project);
        _main = new MainViewModel(_services, _dialogs) { Settings = { ModelName = "qwen" } };
    }

    public void Dispose() => _services.Dispose();

    private Task<Book> AddSaltLanternAsync() =>
        _services.Projects.AddBookAsync(Project, "Salt Lantern", [new("Prologue", "So Malin left.")], TestContext.Current.CancellationToken);

    private async Task<CastingViewModel> OpenAsync()
    {
        await _services.Projects.AddBookAsync(Project, "Stone Lantern", s_chapters, TestContext.Current.CancellationToken);
        await _main.StartCommand.ExecuteAsync(null);
        await _main.Characters.ShowCastingCommand.ExecuteAsync(null);
        return _main.Characters.Casting;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_run_stops_the_speech_server_only_when_both_need_one_graphics_card(bool isShared)
    {
        _main.Settings.SharesCard = isShared;
        CastingViewModel page = await OpenAsync();
        await _services.SpeechHost.EnsureAsync(
            _main.Settings.SpeechServers, SpeechKind.Clone, () => { }, TestContext.Current.CancellationToken);

        await page.FindCommand.ExecuteAsync(null);

        Assert.Equal(isShared ? ["start Lines", "stop Lines"] : ["start Lines"], _services.Servers.Commands);
        Assert.Null(page.Run.Error);
        _services.SpeechHost.Reserve().Dispose();
    }

    [Fact]
    public async Task A_run_does_not_take_the_graphics_card_from_a_speech_job()
    {
        CastingViewModel page = await OpenAsync();
        using IDisposable speech = _services.SpeechHost.Reserve();

        await page.FindCommand.ExecuteAsync(null);

        Assert.Empty(_services.Model.Questions);
        Assert.Contains("graphics card", page.Run.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Find_lists_the_characters_and_write_makes_the_profiles_of_the_checked_ones()
    {
        await AddSaltLanternAsync();
        CastingViewModel page = await OpenAsync();
        page.Choose(["Salt Lantern"]);

        await page.FindCommand.ExecuteAsync(null);

        Assert.Contains("1 character.", page.Run.Status, StringComparison.Ordinal);
        CastRowViewModel row = Assert.Single(page.Cast.Rows);
        Assert.Equal(("Malin", "", "1 time", true, false), (row.Name, row.OtherNames, row.Uses, row.IsChecked, row.HasProfile));

        _services.Model.Answer = q => q.ShapeName switch
        {
            "character" => """{"aliases":[],"facts":[{"field":"Role","value":"scout","quote":"So Malin left"}]}""",
            _ => FakeLanguageModel.ProfileOf("""{"Role":"Scout","Species":"Human"}"""),
        };
        await page.WriteCommand.ExecuteAsync(null);

        Assert.Equal("New or changed profiles: Malin.", page.Run.Status);
        Assert.Equal("Malin", Assert.Single(_main.Characters.Rows).Name);
        Assert.True(page.Cast.Rows[0].HasProfile);
        Assert.False(page.Cast.Rows[0].IsChecked);
        Assert.True(_main.Characters.IsCasting);
    }

    [Fact]
    public async Task All_books_give_one_list_and_one_profile_for_each_character()
    {
        await AddSaltLanternAsync();
        CastingViewModel page = await OpenAsync();
        Assert.True(page.Tree.IsChecked);

        await page.FindCommand.ExecuteAsync(null);

        Assert.StartsWith("The 2 books name 1 character.", page.Run.Status, StringComparison.Ordinal);
        Assert.Equal(("Malin", "3 times"), (Assert.Single(page.Cast.Rows).Name, page.Cast.Rows[0].Uses));
        Assert.Null(page.MissingBooks);

        await page.WriteCommand.ExecuteAsync(null);

        Assert.Equal("New or changed profiles: Malin.", page.Run.Status);
        Assert.Equal(2, _services.Model.Questions.Count(q => q.ShapeName == "character"));
        Assert.Single(_services.Model.Questions, q => q.ShapeName == "profile");
    }

    [Fact]
    public async Task The_next_book_adds_only_its_own_names_and_keeps_the_choice_of_the_user()
    {
        await AddSaltLanternAsync();
        CastingViewModel page = await OpenAsync();
        page.Choose(["Salt Lantern"]);
        await page.FindCommand.ExecuteAsync(null);
        page.Cast.Rows[0].IsChecked = false;
        _services.Model.Questions.Clear();

        page.Tree.SetChecks(_ => true);
        Assert.Equal("The characters of Stone Lantern are not in the list yet.", page.MissingBooks);
        await page.FindCommand.ExecuteAsync(null);

        Assert.Single(_services.Model.Questions);
        Assert.Null(page.MissingBooks);
        Assert.Equal(("3 times", false), (Assert.Single(page.Cast.Rows).Uses, page.Cast.Rows[0].IsChecked));

        page.Tree.SetChecks(_ => false);
        Assert.True(page.Cast.IsEmpty);
    }

    [Fact]
    public async Task A_book_without_its_names_gets_them_before_the_profiles()
    {
        await AddSaltLanternAsync();
        CastingViewModel page = await OpenAsync();
        page.Choose(["Salt Lantern"]);
        await page.FindCommand.ExecuteAsync(null);
        page.Tree.SetChecks(_ => true);
        _services.Model.Questions.Clear();

        await page.WriteCommand.ExecuteAsync(null);

        Assert.Equal("names", _services.Model.Questions[0].ShapeName);
        Assert.Equal(2, _services.Model.Questions.Count(q => q.ShapeName == "character"));
    }

    [Fact]
    public async Task Another_project_starts_with_its_own_books_and_characters()
    {
        CastingViewModel page = await OpenAsync();
        await page.FindCommand.ExecuteAsync(null);
        page.Tree.SetChecks(_ => false);
        _services.Projects.CreateProject("Other");
        await _services.Projects.AddBookAsync("Other", "Stone Lantern", s_chapters, TestContext.Current.CancellationToken);

        await page.OpenAsync("Other");

        Assert.Equal("2 of 2 chapters", page.Tree.Label);
        Assert.True(page.Cast.IsEmpty);
    }

    [Fact]
    public async Task Write_needs_a_list_and_a_checked_character()
    {
        CastingViewModel page = await OpenAsync();
        Assert.False(page.WriteCommand.CanExecute(null));

        page.Cast.Show([new CastName("Malin", ["Malin"], ["Scout"], IsAnimal: false, 3)], []);
        Assert.True(page.WriteCommand.CanExecute(null));
        int notices = 0;
        page.WriteCommand.CanExecuteChanged += (_, _) => notices++;

        page.Cast.Rows[0].IsChecked = false;

        Assert.False(page.WriteCommand.CanExecute(null));
        Assert.Equal(1, notices);
        Assert.Equal("Scout", page.Cast.Rows[0].OtherNames);
    }

    [Fact]
    public async Task The_box_above_the_characters_shows_and_sets_the_checks_of_all()
    {
        CastingViewModel page = await OpenAsync();
        CastName[] names = [.. Enumerable.Range(1, 12).Select(i => new CastName($"Scout {i}", [$"Scout {i}"], [], IsAnimal: false, i))];
        page.Cast.Show(names, []);
        List<string?> changes = [];
        page.Cast.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        Assert.Equal(((bool?)null, "10 of 12 characters"), (page.Cast.IsChecked, page.Cast.Label));

        // The box itself goes from "some" to "none"; a click must give all.
        page.Cast.IsChecked = false;
        Assert.Equal(((bool?)true, "12 of 12 characters"), (page.Cast.IsChecked, page.Cast.Label));
        Assert.Equal([nameof(CastViewModel.IsChecked), nameof(CastViewModel.Label)], changes);

        page.Cast.IsChecked = false;
        Assert.Equal(((bool?)false, "0 of 12 characters"), (page.Cast.IsChecked, page.Cast.Label));

        page.Cast.Rows[3].IsChecked = true;
        Assert.Equal(((bool?)null, "1 of 12 characters"), (page.Cast.IsChecked, page.Cast.Label));
    }

    [Fact]
    public async Task One_character_gets_its_profile_without_a_check_mark()
    {
        await _services.Projects.AddBookAsync(
            Project, "Salt Lantern", [new("Prologue", "So Malin left. So Joel left. And Joel ran.")], TestContext.Current.CancellationToken);

        _services.Model.Answer = q => q.ShapeName switch
        {
            "names" => """{"names":[{"word":"Malin","kind":"person","fullName":"Malin"},{"word":"Joel","kind":"person","fullName":"Joel"}]}""",
            "character" => """{"aliases":[],"facts":[{"field":"Role","value":"scout","quote":"So Malin left"}]}""",
            _ => FakeLanguageModel.ProfileOf("""{"Role":"Scout","Species":"Human"}"""),
        };
        CastingViewModel page = await OpenAsync();
        page.Choose(["Salt Lantern"]);
        await page.FindCommand.ExecuteAsync(null);
        page.Cast.IsChecked = true;
        page.Cast.Rows.Single(r => r.Name == "Malin").IsChecked = false;

        await page.WriteOneCommand.ExecuteAsync(page.Cast.Rows.Single(r => r.Name == "Malin"));

        Assert.Equal("New or changed profiles: Malin.", page.Run.Status);
        Assert.Equal([("Joel", true, false), ("Malin", false, true)], page.Cast.Rows.Select(r => (r.Name, r.IsChecked, r.HasProfile)).Order());
    }

    private async Task<CastingViewModel> OpenWithTwoNamesAsync()
    {
        _services.Model.Answer = _ =>
            """{"names":[{"word":"Malin","kind":"person","fullName":"Malin"},{"word":"Scout","kind":"person","fullName":"Scout Malin"}]}""";

        await _services.Projects.AddBookAsync(
            Project, "Salt Lantern", [new("Prologue", "So Malin left. So Malin ran. So Scout left.")], TestContext.Current.CancellationToken);

        CastingViewModel page = await OpenAsync();
        page.Choose(["Salt Lantern"]);
        await page.FindCommand.ExecuteAsync(null);
        _services.Model.Questions.Clear();
        return page;
    }

    [Fact]
    public async Task The_user_merges_two_characters_and_separates_them_again()
    {
        CastingViewModel page = await OpenWithTwoNamesAsync();
        Assert.Equal(["Malin", "Scout Malin"], page.Cast.Rows.Select(r => r.Name));
        _dialogs.ChosenNames.Enqueue("Malin");

        await page.MergeCommand.ExecuteAsync(page.Cast.Rows[1]);

        Assert.Equal(("Malin", "3 times"), (Assert.Single(page.Cast.Rows).Name, page.Cast.Rows[0].Uses));
        Assert.Equal("Scout Malin and Malin are one character now.", page.Run.Status);

        await page.FindCommand.ExecuteAsync(null);
        Assert.Single(page.Cast.Rows);
        Assert.Empty(_services.Model.Questions);

        _dialogs.ChosenNames.Enqueue("Scout");
        await page.SeparateCommand.ExecuteAsync(page.Cast.Rows[0]);

        Assert.Equal([("Malin", "2 times"), ("Scout", "1 time")], page.Cast.Rows.Select(r => (r.Name, r.Uses)));
    }

    [Fact]
    public async Task A_cancel_or_a_failed_save_keeps_the_characters()
    {
        CastingViewModel page = await OpenWithTwoNamesAsync();
        await page.MergeCommand.ExecuteAsync(page.Cast.Rows[1]);
        Assert.Equal(2, page.Cast.Rows.Count);

        _dialogs.ChosenNames.Enqueue("Malin");
        _services.Projects.FailingSaves = 10;
        await page.MergeCommand.ExecuteAsync(page.Cast.Rows[1]);

        Assert.Equal("The file is in use.", page.Run.Error);
        Assert.Equal(2, page.Cast.Rows.Count);
    }

    [Fact]
    public async Task A_character_with_one_name_has_nothing_to_separate()
    {
        CastingViewModel page = await OpenWithTwoNamesAsync();

        await page.SeparateCommand.ExecuteAsync(page.Cast.Rows[0]);

        Assert.Equal("Malin has no other name to separate.", page.Run.Error);
        Assert.Empty(_dialogs.Choices);
    }

    [Fact]
    public async Task Characters_with_a_shared_word_are_first_in_the_choice()
    {
        CastingViewModel page = await OpenAsync();
        page.Cast.Show(
            [
                new CastName("Nolan", ["Nolan"], [], IsAnimal: false, 9), new CastName("Ollie Barnes", ["Ollie"], [], IsAnimal: false, 8),
                new CastName("Oliver Barnes", ["Barnes"], [], IsAnimal: false, 1),
            ], []);

        await page.MergeCommand.ExecuteAsync(page.Cast.Rows[2]);

        ChoiceViewModel choice = Assert.Single(_dialogs.Choices);
        Assert.Equal(["Ollie Barnes", "Nolan"], choice.Shown.Select(i => i.Name));
    }

    [Fact]
    public async Task Find_again_asks_first_and_replaces_the_merged_names()
    {
        CastingViewModel page = await OpenWithTwoNamesAsync();
        _dialogs.ChosenNames.Enqueue("Malin");
        await page.MergeCommand.ExecuteAsync(page.Cast.Rows[1]);
        _dialogs.Confirm = false;

        await page.FindAgainCommand.ExecuteAsync(null);
        Assert.Empty(_services.Model.Questions);

        _dialogs.Confirm = true;
        await page.FindAgainCommand.ExecuteAsync(null);
        Assert.NotEmpty(_services.Model.Questions);
        Assert.Equal(2, page.Cast.Rows.Count);
    }

    [Fact]
    public async Task The_chapters_open_when_none_is_checked_and_close_when_the_run_starts()
    {
        CastingViewModel page = await OpenAsync();
        Assert.False(page.IsChoosingChapters);
        page.Tree.SetChecks(_ => false);

        await page.FindCommand.ExecuteAsync(null);
        Assert.True(page.IsChoosingChapters);

        page.Tree.SetChecks(_ => true);
        await page.FindCommand.ExecuteAsync(null);
        Assert.False(page.IsChoosingChapters);

        page.ShowChaptersCommand.Execute(null);
        await _main.Characters.ShowCastingCommand.ExecuteAsync(null);
        Assert.False(page.IsChoosingChapters);
    }

    [Fact]
    public async Task All_chapters_are_read_until_the_user_leaves_some_out()
    {
        CastingViewModel page = await OpenAsync();
        Assert.Equal("2 of 2 chapters", page.Tree.Label);
        Assert.False(page.Tree.IsPartial);
        page.Tree.Books[0].Chapters[1].IsChecked = false;
        Assert.True(page.Tree.IsPartial);

        await page.ReadAllCommand.ExecuteAsync(null);

        Assert.Equal("New or changed profiles: Malin.", page.Run.Status);
        Assert.Equal([true, false], page.Tree.Chapters.Select(c => c.IsRead));
        Assert.Equal("1 of 2 chapters", page.Tree.Label);
    }

    [Fact]
    public async Task A_run_needs_a_chapter_and_a_model()
    {
        CastingViewModel page = await OpenAsync();
        page.Tree.SetChecks(_ => false);
        await page.ReadAllCommand.ExecuteAsync(null);
        Assert.Contains("Check one or more chapters", page.Run.Error, StringComparison.Ordinal);

        page.Tree.SetChecks(_ => true);
        _main.Settings.ModelName = "";
        await page.ReadAllCommand.ExecuteAsync(null);

        Assert.Contains("Choose a text model", page.Run.Error, StringComparison.Ordinal);
        Assert.Empty(_services.Model.Questions);
    }

    [Fact]
    public async Task A_run_keeps_the_project_and_can_be_stopped()
    {
        CastingViewModel page = await OpenAsync();
        _services.Model.Gate = new TaskCompletionSource().Task;

        Task run = page.ReadAllCommand.ExecuteAsync(null);
        Assert.False(_main.CanSwitch);
        Assert.False(_main.DeleteProjectCommand.CanExecute(null));
        Assert.False(_main.Books.ImportCommand.CanExecute(null));
        Assert.False(_main.Settings.ChangeLibraryCommand.CanExecute(null));
        await _services.Model.FirstQuestion.WaitAsync(TestContext.Current.CancellationToken);
        Assert.Matches("^Reading .+: passage 1 of 2\\.$", page.Run.Status);
        page.Run.StopCommand.Execute(null);
        await run;

        Assert.True(_main.CanSwitch);
        Assert.Contains("Stopped", page.Run.Status, StringComparison.Ordinal);
        Assert.Null(page.Run.Error);
        Assert.False(page.Run.StopCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_server_that_is_off_gives_a_message()
    {
        CastingViewModel page = await OpenAsync();
        _services.Model.Error = new HttpRequestException("No connection.");

        await page.ReadAllCommand.ExecuteAsync(null);

        Assert.NotNull(page.Run.Error);
        Assert.Contains("continues", page.Run.Status, StringComparison.Ordinal);
        Assert.True(page.Run.IsIdle);
    }

    [Fact]
    public async Task A_book_that_the_user_imports_meanwhile_is_in_the_list()
    {
        CastingViewModel page = await OpenAsync();
        _services.Reader.Source = new SourceText("Salt Lantern", SampleBook.Text);
        var dialogs = new FakeDialogs { PickedFiles = ["book.txt"] };
        var main = new MainViewModel(_services, dialogs);
        await main.StartCommand.ExecuteAsync(null);
        await main.Characters.ShowCastingCommand.ExecuteAsync(null);

        await main.Books.ImportCommand.ExecuteAsync(null);

        Assert.Equal(["Stone Lantern", "Salt Lantern"], main.Characters.Casting.Tree.Books.Select(b => b.Title));
        Assert.Equal("Stone Lantern", Assert.Single(page.Tree.Books).Title);
    }

    [Fact]
    public async Task A_character_in_the_list_goes_back_to_the_profiles()
    {
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Joel"));
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Malin"));
        await OpenAsync();
        Assert.False(_main.Characters.HasSelection);

        _main.Characters.Selected = _main.Characters.Rows[1];
        Assert.False(_main.Characters.IsCasting);
        Assert.Equal("Malin", _main.Characters.Selected?.Name);
    }
}
