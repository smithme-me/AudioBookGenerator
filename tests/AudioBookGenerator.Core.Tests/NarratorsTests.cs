using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class NarratorsTests
{
    private static readonly ChapterRef s_one = SampleBook.Chapter("Chapter 1");
    private static readonly ChapterRef s_two = SampleBook.Chapter("Chapter 2");

    private static readonly Character s_malin = Personas.Toggle(
        Personas.Add(Personas.Add(SampleBook.Character("Malin"), "Child"), "Old"), "Child", s_one);

    private static Character Telling(string? persona, params ChapterRef[] chapters) =>
        Assert.Single(Narrators.Set([s_malin], chapters, "Malin", persona));

    [Fact]
    public void A_chapter_without_a_choice_has_the_standard_narrator() =>
        Assert.Equal(Narrator.Standard, Narrators.Of(s_two, [Telling(persona: null, s_one)]));

    [Fact]
    public void A_character_tells_each_chapter_as_the_persona_that_is_there()
    {
        Character malin = Telling(persona: null, s_one, s_two);

        Assert.Equal("Malin (Child)", Narrators.Of(s_one, [malin]).Label);
        Assert.Equal("Malin", Narrators.Of(s_two, [malin]).Label);
        Assert.Equal("Malin", Narrators.Of(s_one, [Personas.Toggle(malin, "Old", s_one)]).Label);
    }

    [Fact]
    public void A_fixed_persona_tells_the_chapter_of_another_persona() =>
        Assert.Equal("Malin (Old)", Narrators.Of(s_one, [Telling("Old", s_one)]).Label);

    [Fact]
    public void A_new_narrator_takes_the_chapter_from_the_one_before()
    {
        Character malin = Telling("Old", s_one, s_two);
        Character joel = SampleBook.Character("Joel");

        IReadOnlyList<Character> changed = Narrators.Set([malin, joel, SampleBook.Character("Anya")], [s_two], "Joel", persona: null);

        Assert.Equal(["Malin", "Joel"], changed.Select(c => c.Name));
        Assert.Equal(["Malin (Old)", "Joel"], new[] { s_one, s_two }.Select(c => Narrators.Of(c, changed).Label));
        Assert.Empty(Assert.Single(Narrators.Set([malin], [s_one, s_two], characterId: null, persona: null)).Narrations);
        Assert.Empty(Narrators.Set([malin, joel], [s_one, s_two], "Malin", "Old"));
    }

    [Fact]
    public void The_choice_follows_the_name_of_the_persona_and_stays_with_the_character_without_it()
    {
        Character malin = Personas.Rename(Telling("Old", s_one), "Old", "Wise");
        Assert.Equal("Malin (Wise)", Narrators.Of(s_one, [malin]).Label);

        Assert.Equal("Malin (Child)", Narrators.Of(s_one, [Personas.Remove(malin, "Wise")]).Label);
        Assert.Equal("Malin (Child)", Narrators.Of(s_one, [malin with { Personas = s_malin.Personas }]).Label);
    }
}
