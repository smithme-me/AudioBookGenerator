using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Characters;
using AudioBookGenerator.ViewModels.Timeline;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The personas of a character, and its timeline.</summary>
public sealed class PersonasTests : IAsyncLifetime
{
    private const string Project = "The Lanterns";

    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly MainViewModel _main;

    public PersonasTests() => _main = new MainViewModel(_services, _dialogs);

    private CharacterViewModel Profile => Assert.IsType<CharacterViewModel>(_main.Characters.Selected);

    private Character Saved => Assert.Single(_services.Projects.GetCharacters(Project));

    private FieldViewModel Eyes => Profile.Sections.SelectMany(s => s.Fields).Single(f => f.Label == "Eyes");

    public async ValueTask InitializeAsync()
    {
        _services.Projects.CreateProject(Project);
        await _services.Projects.AddBookAsync(Project, "Stone Lantern", [new("1", "a"), new("2", "b"), new("3", "c")], CancellationToken.None);
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Malin", (CharacterField.Eyes, "brown")) with
        {
            Chapters = [SampleBook.Chapter("1")],
            Facts = [new Fact(CharacterField.Eyes, "brown", "her brown eyes", SampleBook.Chapter("1"))],
        });
        await _main.StartCommand.ExecuteAsync(null);
    }

    public ValueTask DisposeAsync()
    {
        _services.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task AddAsync(string name)
    {
        _dialogs.Texts.Enqueue(name);
        await Profile.AddPersonaCommand.ExecuteAsync(null);
    }

    private static string[] Show(TimelineViewModel timeline) =>
        [.. timeline.Groups.Select(g => $"{g.Title}: {string.Join(' ', g.Rows.Select(Show))}")];

    /// <summary>"2+-" is chapter 2, with the character and without its persona.</summary>
    private static string Show(TimelineRowViewModel row) =>
        row.Number + (row.HasCharacter ? "+" : "-") + string.Concat(row.Personas.Select(p => p.IsOn ? "+" : "-"));

    [Fact]
    public async Task A_persona_is_a_part_of_its_character_and_gets_only_what_differs()
    {
        await AddAsync("Herald");
        Assert.Equal("Herald", _main.Characters.SelectedNode?.Name);
        Assert.Equal(("", "Malin: brown"), (Eyes.Text, Eyes.Placeholder));

        Eyes.Text = "white";

        Assert.Equal("brown", Saved.Get(CharacterField.Eyes));
        Assert.Equal("white", Assert.Single(Saved.Personas).Fields[CharacterField.Eyes]);
        Assert.Equal("character portrait, eyes: white", Profile.ImagePrompt);
        Assert.Single(_main.Characters.Rows);

        _main.Characters.SelectedNode = Profile;
        Assert.Equal("brown", Eyes.Text);
        Assert.Equal("character portrait, eyes: brown", Profile.ImagePrompt);
    }

    [Fact]
    public async Task A_persona_shows_only_the_quotes_of_its_chapters()
    {
        await AddAsync("Herald");
        Assert.False(Eyes.HasFacts);

        Profile.Timeline.ToggleCommand.Execute(Profile.Timeline.Groups[0].Rows[0].Personas[0]);

        Assert.True(Eyes.HasFacts);
    }

    [Fact]
    public async Task A_persona_can_be_renamed_and_deleted()
    {
        await AddAsync("Ghost");
        _dialogs.Texts.Enqueue("Herald");
        PersonaViewModel node = Assert.Single(Profile.Personas);
        await node.RenameCommand.ExecuteAsync(null);
        Eyes.Text = "white";
        Persona saved = Assert.Single(Saved.Personas);
        Assert.Equal(("Herald", "white"), (saved.Name, saved.Fields[CharacterField.Eyes]));
        Assert.Same(node, _main.Characters.SelectedNode);

        await Assert.IsAssignableFrom<ICastNode>(_main.Characters.SelectedNode).DeleteCommand.ExecuteAsync(null);

        Assert.Empty(Saved.Personas);
        Assert.Equal("brown", Eyes.Text);
        Assert.Same(Profile, _main.Characters.SelectedNode);
    }

    [Fact]
    public async Task A_persona_of_a_character_that_is_not_selected_can_change_too()
    {
        await AddAsync("Ghost");
        CharacterViewModel malin = Profile;
        _dialogs.Texts.Enqueue("Joel");
        await _main.Characters.AddCommand.ExecuteAsync(null);

        _dialogs.Texts.Enqueue("Herald");
        await malin.Personas[0].RenameCommand.ExecuteAsync(null);
        Assert.Equal("Joel", _main.Characters.SelectedNode?.Name);

        await malin.Personas[0].DeleteCommand.ExecuteAsync(null);
        Assert.Equal("Joel", _main.Characters.SelectedNode?.Name);

        _dialogs.Texts.Enqueue("Child");
        await malin.AddPersonaCommand.ExecuteAsync(null);
        Assert.Equal(("Child", malin), (_main.Characters.SelectedNode?.Name, Profile));
    }

    [Fact]
    public async Task A_name_that_the_character_has_makes_no_second_persona()
    {
        await AddAsync("Ghost");
        _main.Characters.SelectedNode = Profile;

        await AddAsync("ghost");

        Assert.Single(Saved.Personas);
        Assert.Equal("Ghost", _main.Characters.SelectedNode?.Name);
    }

    [Fact]
    public async Task The_tree_cannot_take_the_selection_away()
    {
        await AddAsync("Ghost");

        _main.Characters.SelectedNode = null;

        Assert.Equal("Ghost", _main.Characters.SelectedNode?.Name);
    }

    [Fact]
    public async Task The_timeline_has_the_personas_of_each_chapter_and_a_click_changes_them()
    {
        await AddAsync("Herald");
        TimelineViewModel timeline = Profile.Timeline;
        Assert.Equal(["Stone Lantern: 1+- 2-- 3--"], Show(timeline));

        timeline.Groups[0].Rows[1].IsOpen = true;
        timeline.ToggleCommand.Execute(timeline.Groups[0].Rows[1].Personas[0]);

        Assert.Equal(["Stone Lantern: 1+- 2-+ 3--"], Show(timeline));
        Assert.Equal([SampleBook.Chapter("2")], Assert.Single(Saved.Personas).Chapters);
        Assert.Equal([false, true, false], timeline.Groups[0].Rows.Select(r => r.IsOpen));
        Assert.Equal("Herald", Assert.Single(timeline.Groups[0].Rows[1].Marks).Persona);
    }
}
