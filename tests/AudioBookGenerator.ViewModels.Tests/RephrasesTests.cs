using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Audiobooks;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The drawer with the spellings for the voices, on the Audio page.</summary>
public sealed class RephrasesTests : IAsyncLifetime
{
    private const string Project = "The Lanterns";

    private readonly FakeServices _services = new();
    private readonly MainViewModel _main;

    public RephrasesTests() => _main = new MainViewModel(_services, new FakeDialogs());

    private RephrasesViewModel Rephrases => _main.Audio.Rephrases;

    private IReadOnlyList<Rephrase> Saved => _services.Projects.GetRephrases(Project);

    public async ValueTask InitializeAsync()
    {
        _services.Projects.CreateProject(Project);
        _services.Projects.CreateProject("Other");
        _services.Projects.SaveRephrases(Project, [new Rephrase("Tynes", "Tines")]);
        await _main.StartCommand.ExecuteAsync(null);
    }

    public ValueTask DisposeAsync()
    {
        _services.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public void A_line_is_saved_when_it_has_both_texts()
    {
        Rephrases.ToggleCommand.Execute(null);
        Rephrases.AddCommand.Execute(null);
        RephraseViewModel row = Rephrases.Rows[1];
        Assert.True(row.IsEmpty);

        row.Text = " gaol ";
        Assert.Equal([new Rephrase("Tynes", "Tines")], Saved);

        row.Spoken = "jail";
        Assert.Equal([new Rephrase("Tynes", "Tines"), new Rephrase("gaol", "jail")], Saved);
    }

    [Fact]
    public void A_deleted_line_leaves_the_project()
    {
        Rephrases.ToggleCommand.Execute(null);

        Rephrases.DeleteCommand.Execute(Rephrases.Rows[0]);

        Assert.Empty(Rephrases.Rows);
        Assert.Empty(Saved);
    }

    [Fact]
    public void Another_project_shows_its_own_lines_in_the_open_drawer()
    {
        Rephrases.ToggleCommand.Execute(null);
        Assert.Single(Rephrases.Rows);

        _main.SelectedProject = "Other";

        Assert.True(Rephrases.IsOpen);
        Assert.Empty(Rephrases.Rows);
    }

    [Fact]
    public void A_failed_load_says_why_and_lets_nobody_replace_the_file()
    {
        _services.Projects.Error = new DataException("The file is damaged.", innerException: null);

        Rephrases.ToggleCommand.Execute(null);

        Assert.Equal("The file is damaged.", Rephrases.Error);
        Assert.False(Rephrases.AddCommand.CanExecute(null));
    }

    [Fact]
    public void A_failed_save_says_why_and_the_next_one_saves_all()
    {
        Rephrases.ToggleCommand.Execute(null);
        _services.Projects.FailingSaves = 1;

        Rephrases.Rows[0].Spoken = "Tains";
        Assert.Equal("The file is in use.", Rephrases.Error);

        Rephrases.Rows[0].Text = "Tyne";
        Assert.Null(Rephrases.Error);
        Assert.Equal([new Rephrase("Tyne", "Tains")], Saved);
    }
}
