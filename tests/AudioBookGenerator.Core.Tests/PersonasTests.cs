using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class PersonasTests
{
    private static readonly Character s_malin = Personas.SetField(
        Personas.Add(SampleBook.Character("Malin", (CharacterField.Hair, "black"), (CharacterField.Eyes, "brown")), "Herald"),
        "Herald",
        CharacterField.Eyes,
        "white");

    [Fact]
    public void A_persona_has_its_own_texts_over_those_of_its_character()
    {
        Assert.Equal("character portrait, hair: black, eyes: white", ImagePrompt.From(Personas.View(s_malin, "Herald")));
        Assert.Equal("character portrait, hair: black, eyes: brown", ImagePrompt.From(Personas.View(s_malin, persona: null)));
    }

    [Fact]
    public void An_own_prompt_is_only_for_its_persona()
    {
        Character own = ImagePrompt.SetOwn(s_malin, persona: null, "a scout");

        Assert.Equal("a scout", ImagePrompt.Of(own, persona: null));
        Assert.Equal("character portrait, hair: black, eyes: white", ImagePrompt.Of(own, "Herald"));
        Assert.Equal("a ghost", ImagePrompt.Of(ImagePrompt.SetOwn(own, "Herald", "a ghost"), "Herald"));
    }

    [Theory]
    [InlineData("  ")]
    [InlineData("character portrait, hair: black, eyes: brown")]
    public void A_prompt_that_says_nothing_new_follows_the_profile(string text)
    {
        Character changed = ImagePrompt.SetOwn(ImagePrompt.SetOwn(s_malin, persona: null, "a scout"), persona: null, text);

        Assert.Equal("", ImagePrompt.Own(changed, persona: null));
    }

    [Fact]
    public void The_model_never_writes_the_own_prompt_of_the_user() => Assert.DoesNotContain(
        ProfileFields.Written.Concat(ProfileFields.WrittenOfPersona).Concat(ProfileFields.FromBook), f => f.Field == CharacterField.ImagePrompt);

    [Fact]
    public void The_way_of_speech_is_a_fact_from_the_book_and_no_field_of_the_profile()
    {
        IEnumerable<FieldInfo> profile = ProfileFields.All.Concat(ProfileFields.Written).Concat(ProfileFields.WrittenOfPersona);

        Assert.Contains(CharacterField.SpeakingStyle, ProfileFields.FromBook.Select(f => f.Field));
        Assert.DoesNotContain(CharacterField.SpeakingStyle, profile.Select(f => f.Field));
    }

    [Fact]
    public void An_empty_text_shows_the_text_of_the_character_again()
    {
        Character changed = Personas.SetField(s_malin, "Herald", CharacterField.Eyes, " ");

        Assert.Equal("brown", Personas.View(changed, "Herald").Get(CharacterField.Eyes));
    }

    [Theory]
    [InlineData("")]
    [InlineData("HERALD")]
    public void A_name_is_used_once(string name)
    {
        Assert.Same(s_malin, Personas.Add(s_malin, name));
        Assert.Same(s_malin, Personas.Rename(s_malin, "Herald", name));
    }

    [Fact]
    public void Two_personas_can_share_a_chapter()
    {
        ChapterRef chapter = SampleBook.Chapter("1");
        Character both = Personas.Toggle(Personas.Toggle(Personas.Add(s_malin, "Scout"), "Scout", chapter), "Herald", chapter);
        Assert.All(both.Personas, p => Assert.Equal([chapter], p.Chapters));

        Character one = Personas.Toggle(both, "Scout", chapter);

        Assert.Empty(Personas.Find(one, "Scout")!.Chapters);
        Assert.Single(Personas.Find(one, "Herald")!.Chapters);
    }

    [Fact]
    public void Remove_takes_the_persona_and_keeps_the_character()
    {
        Character removed = Personas.Remove(s_malin, "Herald");

        Assert.Empty(removed.Personas);
        Assert.Equal("brown", removed.Get(CharacterField.Eyes));
    }
}
