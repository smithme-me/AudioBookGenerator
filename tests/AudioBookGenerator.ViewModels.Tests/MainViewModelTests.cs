using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The projects, and the way to the settings.</summary>
public sealed class MainViewModelTests : IDisposable
{
    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();

    public void Dispose() => _services.Dispose();

    private async Task<MainViewModel> StartAsync(params string[] projects)
    {
        foreach (string project in projects)
        {
            _services.Projects.CreateProject(project);
            _services.Projects.SaveCharacter(project, SampleBook.Character("Hero of " + project));
        }

        var main = new MainViewModel(_services, _dialogs);
        await main.StartCommand.ExecuteAsync(null);
        return main;
    }

    [Fact]
    public async Task The_first_start_has_no_project()
    {
        MainViewModel main = await StartAsync();

        Assert.True(main.HasNoProject);
        Assert.False(main.DeleteProjectCommand.CanExecute(null));
        Assert.False(main.OpenFolderCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_new_project_opens_at_once_and_at_the_next_start()
    {
        MainViewModel main = await StartAsync("A");
        _dialogs.Texts.Enqueue("The Lanterns");

        await main.AddProjectCommand.ExecuteAsync(null);

        Assert.Equal("The Lanterns", main.SelectedProject);
        Assert.Equal("The Lanterns", (await StartAsync()).SelectedProject);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task A_new_project_opens_on_the_books_and_a_failed_one_leaves_the_page(int page)
    {
        MainViewModel main = await StartAsync("A");
        main.Page = page;
        _dialogs.Texts.Enqueue("A");
        await main.AddProjectCommand.ExecuteAsync(null);
        Assert.Equal(page, main.Page);

        _dialogs.Texts.Enqueue("The Lanterns");
        await main.AddProjectCommand.ExecuteAsync(null);

        Assert.Equal(("The Lanterns", 0), (main.SelectedProject, main.Page));
    }

    [Fact]
    public async Task A_project_shows_its_own_characters()
    {
        MainViewModel main = await StartAsync("A", "B");

        main.SelectedProject = "B";

        Assert.Equal("Hero of B", Assert.Single(main.Characters.Rows).Name);
    }

    [Fact]
    public async Task A_name_that_exists_gives_a_message()
    {
        MainViewModel main = await StartAsync("A");
        _dialogs.Texts.Enqueue("A");

        await main.AddProjectCommand.ExecuteAsync(null);

        Assert.Contains("already", main.Error, StringComparison.Ordinal);
        Assert.Equal("A", main.SelectedProject);
    }

    [Fact]
    public async Task Delete_asks_first()
    {
        MainViewModel main = await StartAsync("A", "B");
        _dialogs.Confirm = false;
        await main.DeleteProjectCommand.ExecuteAsync(null);
        Assert.Equal(["A", "B"], main.Projects);

        _dialogs.Confirm = true;
        await main.DeleteProjectCommand.ExecuteAsync(null);

        Assert.Equal(["B"], main.Projects);
        Assert.Equal("B", main.SelectedProject);
        Assert.Contains("all books, characters and other files", _dialogs.Confirmations[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Refresh_shows_what_changed_on_the_disk()
    {
        MainViewModel main = await StartAsync("A");
        _services.Projects.SaveCharacter("A", SampleBook.Character("Joel"));

        await main.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(2, main.Characters.Rows.Count);
    }

    [Fact]
    public async Task A_library_that_cannot_be_read_gives_a_message()
    {
        _services.Projects.Error = new DataException("The disk is gone.", innerException: null);

        Assert.Equal("The disk is gone.", (await StartAsync()).Error);
    }

    [Fact]
    public async Task The_folder_button_opens_the_folder_of_the_project()
    {
        MainViewModel main = await StartAsync("A");

        main.OpenFolderCommand.Execute(null);

        Assert.Equal(["library/A"], _dialogs.Folders);
    }

    [Fact]
    public async Task The_settings_button_opens_the_settings_dialog()
    {
        MainViewModel main = await StartAsync();

        await main.OpenSettingsCommand.ExecuteAsync(null);

        Assert.Same(main.Settings, _dialogs.Settings);
    }
}
