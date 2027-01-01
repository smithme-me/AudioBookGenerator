using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class CastTests
{
    private static readonly ChapterRef s_chapter = SampleBook.Chapter("Chapter 1");

    private static readonly WrittenProfile s_written = new(
        new Dictionary<CharacterField, string> { [CharacterField.Hair] = "black", [CharacterField.Role] = "Scout" },
        Voice: null,
        []);

    private static Persona PersonaIn(string name, params string[] chapters) =>
        new(name, new Dictionary<CharacterField, string>(), [.. chapters.Select(SampleBook.Chapter)]);

    private static Fact Hair(string value) => new(CharacterField.Hair, value, "a quote", s_chapter);

    [Fact]
    public void One_character_under_two_names_is_one_member_with_each_fact_once()
    {
        CastMember member = Assert.Single(Cast.Join(
        [
            new Sighting("Malin", [], s_chapter, [Hair("black")]),
            new Sighting("Scout Malin", ["Malin"], SampleBook.Chapter("Chapter 2"), [Hair("Black."), Hair("short")]),
        ]));

        Assert.Equal("Malin", member.Name);
        Assert.Equal(["Scout Malin"], member.Aliases);
        Assert.Equal(["black", "short"], member.Facts.Select(f => f.Value));
        Assert.Equal([s_chapter, SampleBook.Chapter("Chapter 2")], member.Chapters);
    }

    [Fact]
    public void Two_characters_with_one_shared_alias_stay_two() =>
        Assert.Equal(2, Cast.Join([new Sighting("Malin", ["Captain"], s_chapter, []), new Sighting("Joel", ["Captain"], s_chapter, [])]).Count);

    [Fact]
    public void Two_forms_of_a_full_name_get_one_entry() => Assert.Single(Cast.Join(
        [new Sighting("Greg Alan Miller", ["Greg"], s_chapter, []), new Sighting("Greg Miller", ["Greg"], s_chapter, [])]));

    [Theory]
    [InlineData("Malin", "MALIN", true)]
    [InlineData("The Herald", "Herald", true)]
    [InlineData("Lord  Rowan", "Lord Rowan", true)]
    [InlineData("Malin", "Malina", false)]
    public void Names_are_the_same_without_capitals_spaces_and_the(string first, string second, bool same) =>
        Assert.Equal(same, Names.AreSame(first, second));

    [Fact]
    public void A_profile_from_the_book_gets_the_new_texts_and_keeps_the_notes()
    {
        Character saved = SampleBook.Character("Malin", (CharacterField.Hair, "brown"), (CharacterField.Notes, "mine"));

        Character updated = Cast.Update(saved, new CastMember("Malin", [], [Hair("black")], [s_chapter]), s_written);

        Assert.Equal("black", updated.Get(CharacterField.Hair));
        Assert.Equal("mine", updated.Get(CharacterField.Notes));
        Assert.Single(updated.Facts);
    }

    [Theory]
    [InlineData(false, "Scout Malin")]
    [InlineData(true, "Flint;Scout Malin")]
    public void A_wrong_alias_goes_away_unless_the_user_edited_the_profile(bool isEdited, string aliases)
    {
        Character saved = SampleBook.Character("Malin") with { Aliases = ["Flint"], IsEdited = isEdited };

        Character updated = Cast.Update(saved, new CastMember("Malin", ["Scout Malin"], [], []), s_written);

        Assert.Equal(aliases, string.Join(';', updated.Aliases));
    }

    [Fact]
    public void A_profile_that_the_user_edited_only_gets_its_empty_fields()
    {
        Character saved = SampleBook.Character("Captain Malin", (CharacterField.Hair, "brown")) with { IsEdited = true };

        Character updated = Cast.Update(saved, new CastMember("Malin", [], [], []), s_written);

        Assert.Equal("Captain Malin", updated.Name);
        Assert.Equal(["Malin"], updated.Aliases);
        Assert.Equal("brown", updated.Get(CharacterField.Hair));
        Assert.Equal("Scout", updated.Get(CharacterField.Role));
    }

    [Fact]
    public void An_image_prompt_has_the_looks_only()
    {
        Character malin = SampleBook.Character(
            "Malin", (CharacterField.Hair, "short,\r\nblack."), (CharacterField.Gender, "Female"), (CharacterField.Role, "Scout"));

        Assert.Equal("character portrait, Female, hair: short, black", ImagePrompt.From(malin));
        Assert.Equal("", ImagePrompt.From(SampleBook.Character("Joel", (CharacterField.Role, "Scout"), (CharacterField.Species, "human"))));
        Character flint = SampleBook.Character("Flint", (CharacterField.Species, "Giant falcon"), (CharacterField.Eyes, "amber"));
        Assert.Equal("portrait of a creature, not human: Giant falcon, eyes: amber", ImagePrompt.From(flint));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData(" mal ", true)]
    [InlineData("captain", true)]
    [InlineData("SCOUT", true)]
    [InlineData("ghost", true)]
    [InlineData("joel", false)]
    public void The_search_looks_at_names_personas_and_role(string text, bool matches)
    {
        Character malin = SampleBook.Character("Malin", (CharacterField.Role, "Scout")) with
        {
            Aliases = ["Captain"],
            Personas = [PersonaIn("Ghost", "1")],
        };

        Assert.Equal(matches, CharacterFilter.Matches(malin, text));
    }

    [Fact]
    public void A_profile_from_the_book_gets_the_new_personas()
    {
        Character saved = SampleBook.Character("Malin") with { Personas = [PersonaIn("Child", "1")] };

        Character updated = Cast.Update(saved, new CastMember("Malin", [], [], []), s_written with { Personas = [PersonaIn("Scout", "1")] });

        Assert.Equal("Scout", Assert.Single(updated.Personas).Name);
    }

    [Fact]
    public void Personas_that_the_user_edited_stay_and_get_the_chapters_that_nobody_has()
    {
        Character saved = SampleBook.Character("Malin") with { IsEdited = true, Personas = [PersonaIn("Scout", "1"), PersonaIn("Ghost", "2")] };
        WrittenProfile written = s_written with { Personas = [PersonaIn("scout", "1", "2", "3"), PersonaIn("Herald", "4")] };

        IReadOnlyList<Persona> personas = Cast.Update(saved, new CastMember("Malin", [], [], []), written).Personas;

        Assert.Equal(["Scout", "Ghost", "Herald"], personas.Select(p => p.Name));
        Assert.Equal([SampleBook.Chapter("1"), SampleBook.Chapter("3")], personas[0].Chapters);
        Assert.Equal([SampleBook.Chapter("2")], personas[1].Chapters);
    }
}
