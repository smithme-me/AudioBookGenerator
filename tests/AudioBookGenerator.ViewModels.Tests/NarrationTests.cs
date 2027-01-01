using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Audiobooks;
using AudioBookGenerator.ViewModels.Characters;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The narrator of each chapter, on the Audio page.</summary>
public sealed class NarrationTests : IAsyncLifetime
{
    private const string Project = "The Lanterns";

    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly MainViewModel _main;

    public NarrationTests() => _main = new MainViewModel(_services, _dialogs);

    private NarrationViewModel Narration => _main.Audio.Narration;

    private IEnumerable<string> Labels => _main.Books.Tree.Chapters.Select(c => c.Narrator);

    public async ValueTask InitializeAsync()
    {
        _services.Projects.CreateProject(Project);
        await _services.Projects.AddBookAsync(Project, "Stone Lantern", SampleBook.Chapters, CancellationToken.None);
        Character malin = Personas.Add(Personas.Add(SampleBook.Character("Malin"), "Child"), "Old");
        _services.Projects.SaveCharacter(Project, Personas.Toggle(malin, "Child", SampleBook.Chapter("Chapter 1")));
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Joel"));
        await _main.StartCommand.ExecuteAsync(null);
        _main.Page = 2;
    }

    public ValueTask DisposeAsync()
    {
        _services.Dispose();
        return ValueTask.CompletedTask;
    }

    private void Choose(string title)
    {
        Narration.ListCommand.Execute(null);
        Narration.Choices.Single(c => c.Title == title).ChooseCommand.Execute(null);
    }

    [Fact]
    public void The_checked_chapters_get_the_narrator_that_the_user_chooses()
    {
        Assert.All(Labels, l => Assert.Equal("", l));
        _main.Books.Tree.SetChecks(_ => true);

        Choose("Malin");
        Assert.Equal(["Told by Malin (Child)", "Told by Malin"], Labels);

        _main.Books.Tree.Books[0].Chapters[0].IsChecked = false;
        Choose("Malin (Old)");
        Assert.Equal(["Told by Malin (Child)", "Told by Malin (Old)"], Labels);

        Choose("Narrator");
        Assert.Equal(["Told by Malin (Child)", ""], Labels);
        Assert.False(_services.Projects.GetCharacters(Project)[0].IsEdited);
    }

    [Fact]
    public void A_later_change_of_the_profile_keeps_the_choice()
    {
        Choose("Malin");
        CharacterViewModel malin = _main.Characters.Rows.Single(r => r.Name == "Malin");

        malin.Name = "Malin of Alder";
        _main.Page = 0;
        _main.Page = 2;

        Assert.Equal(["Told by Malin of Alder (Child)", ""], Labels);
    }

    [Fact]
    public void The_list_has_each_persona_and_the_search_makes_it_shorter()
    {
        Narration.ListCommand.Execute(null);
        Assert.Equal(["Narrator", "Malin", "Malin (Child)", "Malin (Old)", "Joel"], Narration.Choices.Select(c => c.Title));

        Narration.FilterText = " OLD ";
        Assert.Equal(["Malin (Old)"], Narration.Choices.Select(c => c.Title));

        Narration.ListCommand.Execute(null);
        Assert.Equal(5, Narration.Choices.Count);
    }

    [Fact]
    public void Without_a_checked_chapter_there_is_no_choice()
    {
        _main.Books.Tree.SetChecks(_ => false);

        Narration.ListCommand.Execute(null);

        Assert.False(Narration.CanChoose);
        Assert.Contains("Select", Narration.Question, StringComparison.Ordinal);
    }

    [Fact]
    public void The_narrator_has_its_profile_before_the_first_audio_and_keeps_the_changes()
    {
        CharacterViewModel narrator = _main.Characters.Rows.Single(r => r.Name == "Narrator");
        Assert.Contains("male voice", narrator.VoiceText.Text, StringComparison.Ordinal);

        narrator.VoiceText.Text = "A deep voice.";
        _main.Page = 0;
        _main.Page = 2;

        Character saved = Assert.Single(_services.Projects.GetCharacters(Project), c => c.Name == "Narrator");
        Assert.Equal("A deep voice.", saved.Get(CharacterField.VoiceDescription));
    }

    [Fact]
    public async Task Without_a_book_no_profile_is_made()
    {
        _services.Projects.CreateProject("Empty");
        await _main.RefreshCommand.ExecuteAsync(null);

        _main.SelectedProject = "Empty";

        Assert.Empty(_services.Projects.GetCharacters("Empty"));
    }

    [Fact]
    public async Task A_narrator_profile_that_cannot_be_saved_gives_a_message()
    {
        _services.Projects.DeleteCharacter(Project, "Narrator");
        await _main.RefreshCommand.ExecuteAsync(null);
        _services.Projects.DeleteCharacter(Project, "Narrator");
        _main.Page = 0;
        _main.Characters.Reload();
        _services.Projects.FailingSaves = 1;

        _main.Page = 2;

        Assert.Equal("The file is in use.", _main.Run.Error);
    }

    [Fact]
    public void A_profile_that_cannot_be_saved_gives_a_message_and_the_narrator_stays()
    {
        _services.Projects.FailingSaves = 1;

        Choose("Joel");

        Assert.Equal("The file is in use.", _main.Run.Error);
        Assert.Equal(["", ""], Labels);
    }
}
