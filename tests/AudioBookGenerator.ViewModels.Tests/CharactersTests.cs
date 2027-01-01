using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Characters;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The list of characters, and the profile that saves each change.</summary>
public sealed class CharactersTests : IDisposable
{
    private const string Project = "The Lanterns";

    private readonly FakeServices _services = new();
    private readonly FakeProjectStore _store;
    private readonly FakeDialogs _dialogs = new();

    public CharactersTests()
    {
        _store = _services.Projects;
        _store.CreateProject(Project);
        Character malin = SampleBook.Character("Malin", (CharacterField.Role, "Scout"), (CharacterField.Hair, "black"));
        var hair = new Fact(CharacterField.Hair, "black", "her black hair", SampleBook.Chapter("Chapter 1"));
        _store.SaveCharacter(Project, malin with { Facts = [hair] });
        _store.SaveCharacter(Project, SampleBook.Character("Joel"));
    }

    public void Dispose() => _services.Dispose();

    private Character Saved(string name) => _store.GetCharacters(Project).Single(c => c.Name == name);

    private CharactersViewModel Open()
    {
        CharactersViewModel page = new MainViewModel(_services, _dialogs).Characters;
        page.Open(Project);
        return page;
    }

    private static FieldViewModel FieldOf(CharacterViewModel? profile, string label) =>
        Assert.IsType<CharacterViewModel>(profile).Sections.SelectMany(s => s.Fields).Single(f => f.Label == label);

    [Fact]
    public void The_first_character_opens_with_its_facts()
    {
        CharactersViewModel page = Open();

        FieldViewModel hair = FieldOf(page.Selected, "Hair");
        Assert.Equal("black", hair.Text);
        Assert.Equal("\u201cher black hair\u201d", Assert.Single(hair.Facts).Quote);
        Assert.False(FieldOf(page.Selected, "Eyes").HasFacts);
    }

    [Fact]
    public void A_changed_field_is_saved_and_changes_the_image_prompt()
    {
        CharactersViewModel page = Open();

        FieldOf(page.Selected, "Eyes").Text = "green";

        Assert.Equal("green", Saved("Malin").Get(CharacterField.Eyes));
        Assert.True(Saved("Malin").IsEdited);
        Assert.Contains("eyes: green", page.Selected?.ImagePrompt, StringComparison.Ordinal);

        FieldOf(page.Selected, "Eyes").Text = " ";
        Assert.DoesNotContain(CharacterField.Eyes, Saved("Malin").Fields.Keys);
    }

    [Fact]
    public void A_text_that_does_not_change_is_not_saved()
    {
        CharactersViewModel page = Open();
        int saves = _store.Saves;

        FieldOf(page.Selected, "Hair").Text = "black";

        Assert.Equal(saves, _store.Saves);
        Assert.False(Saved("Malin").IsEdited);
    }

    [Fact]
    public void A_new_name_keeps_the_old_one_as_an_alias()
    {
        CharacterViewModel malin = Open().Rows[0];

        malin.Name = " Malin of Fenby ";
        malin.Aliases = "Scout Malin; Malin ;";

        Assert.Equal(["Scout Malin", "Malin"], Saved("Malin of Fenby").Aliases);
        Assert.Equal("Scout Malin; Malin", malin.Aliases);
        Assert.Equal(2, _store.GetCharacters(Project).Count);
    }

    [Theory]
    [InlineData("a;b:c|d", "a; b; c; d")]
    [InlineData("a\r\nb\nc", "a; b; c")]
    [InlineData(" ;: |; \n", "")]
    [InlineData("Malin, the scout; b; B", "Malin, the scout; b")]
    public void The_other_names_have_one_of_many_separators_between_them(string typed, string shown)
    {
        CharacterViewModel malin = Open().Rows[0];

        malin.Aliases = typed;

        Assert.Equal(shown, malin.Aliases);
    }

    [Fact]
    public void An_empty_name_is_refused()
    {
        CharacterViewModel malin = Open().Rows[0];

        malin.Name = " ";

        Assert.Equal("Malin", malin.Name);
    }

    [Fact]
    public void A_failed_save_gives_a_message_and_the_next_one_saves_both_texts()
    {
        CharactersViewModel page = Open();
        _store.Error = new DataException("The file is in use.", innerException: null);
        FieldOf(page.Selected, "Eyes").Text = "green";
        Assert.Equal("The file is in use.", page.Error);

        _store.Error = null;
        FieldOf(page.Selected, "Skin").Text = "pale";

        Assert.Null(page.Error);
        Assert.Equal("green", Saved("Malin").Get(CharacterField.Eyes));
        Assert.Equal("pale", Saved("Malin").Get(CharacterField.Skin));
    }

    [Fact]
    public async Task A_new_character_is_selected_and_empty()
    {
        CharactersViewModel page = Open();
        page.FilterText = "malin";
        _dialogs.Texts.Enqueue("Anya");

        await page.AddCommand.ExecuteAsync(null);

        Assert.Equal("Anya", page.Selected?.Name);
        Assert.Equal(3, page.Rows.Count);
    }

    [Fact]
    public async Task A_cancel_adds_nothing()
    {
        CharactersViewModel page = Open();
        _dialogs.Texts.Enqueue(null);

        await page.AddCommand.ExecuteAsync(null);

        Assert.Equal(2, page.Rows.Count);
    }

    [Fact]
    public async Task Delete_asks_first()
    {
        CharactersViewModel page = Open();
        _dialogs.Confirm = false;
        await page.Rows[0].DeleteCommand.ExecuteAsync(null);
        Assert.Equal(2, page.Rows.Count);

        _dialogs.Confirm = true;
        await page.Rows[0].DeleteCommand.ExecuteAsync(null);

        Assert.Equal("Joel", Assert.Single(page.Rows).Name);
        Assert.False(page.HasSelection);
    }

    [Fact]
    public void The_search_shows_the_matches()
    {
        CharactersViewModel page = Open();

        page.FilterText = "jo";
        Assert.Equal("Joel", Assert.Single(page.Rows).Name);

        page.ClearFilterCommand.Execute(null);
        Assert.Equal(2, page.Rows.Count);
        Assert.False(page.HasFilter);
    }

    [Fact]
    public void A_reload_keeps_the_selected_profile_and_shows_the_new_text()
    {
        CharactersViewModel page = Open();
        CharacterViewModel? before = page.Selected;
        _store.SaveCharacter(Project, Saved("Malin") with { Fields = new Dictionary<CharacterField, string> { [CharacterField.Hair] = "grey" } });

        page.Reload();

        Assert.Same(before, page.Selected);
        Assert.Equal("grey", FieldOf(page.Selected, "Hair").Text);
    }

    [Fact]
    public void An_own_image_prompt_stays_until_the_user_lets_it_follow_the_profile_again()
    {
        CharacterViewModel malin = Assert.IsType<CharacterViewModel>(Open().Selected);

        malin.ImagePrompt = " A scout on a falcon. ";
        FieldOf(malin, "Eyes").Text = "green";

        Assert.Equal("A scout on a falcon.", malin.ImagePrompt);
        Assert.True(malin.HasOwnImagePrompt);
        Assert.Equal("A scout on a falcon.", Saved("Malin").Get(CharacterField.ImagePrompt));

        malin.ResetImagePromptCommand.Execute(null);

        Assert.Equal("character portrait, hair: black, eyes: green", malin.ImagePrompt);
        Assert.False(malin.HasOwnImagePrompt);
        Assert.DoesNotContain(CharacterField.ImagePrompt, Saved("Malin").Fields.Keys);
    }

    [Fact]
    public void Each_text_is_on_one_tab()
    {
        CharacterViewModel malin = Assert.IsType<CharacterViewModel>(Open().Selected);

        IReadOnlyList<SectionViewModel>[] tabs = [malin.Identity, malin.Appearance, malin.Development];

        string[] labels = [.. tabs.SelectMany(t => t).SelectMany(s => s.Fields).Select(f => f.Label)];
        Assert.Equal(malin.Sections.SelectMany(s => s.Fields).Select(f => f.Label).Order(), labels.Order());
        Assert.Equal(["Changes"], malin.Development.SelectMany(s => s.Fields).Select(f => f.Label));
    }

    [Fact]
    public void The_image_prompt_is_copied()
    {
        CharactersViewModel page = Open();

        page.CopyImagePromptCommand.Execute(null);

        Assert.Equal(["character portrait, hair: black"], _dialogs.Copied);
    }
}
