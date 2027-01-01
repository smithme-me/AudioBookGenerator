using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class TakesTests
{
    private static readonly Character s_malin = Personas.Add(SampleBook.Character("Malin", (CharacterField.Gender, "Female")), "Herald");

    private static VoiceTake Take(string id, string? persona) => new(id, persona, "a voice", "a text", IsUsed: false);

    [Fact]
    public void A_new_sample_is_used_and_the_personas_do_not_mix()
    {
        Character malin = Takes.Add(Takes.Add(Takes.Add(s_malin, Take("1", persona: null)), Take("2", persona: null)), Take("3", "Herald"));

        Assert.Equal("2", Takes.Used(malin, persona: null)?.Id);
        Assert.Equal("3", Takes.Used(malin, "Herald")?.Id);
        Assert.Equal("1", Takes.Used(Takes.Use(malin, "1"), persona: null)?.Id);
    }

    [Fact]
    public void A_new_sample_has_its_own_settings_and_not_those_of_the_last_one()
    {
        var slow = new VoiceSettings { Pace = 85 };

        Character malin = Takes.Add(Takes.Add(s_malin, Take("1", persona: null) with { Settings = slow }), Take("2", persona: null));

        Assert.Equal([slow, null], malin.Voices.Select(v => v.Settings));
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void A_number_from_a_file_stays_inside_the_limits(int number)
    {
        var settings = new VoiceSettings { Language = "Martian" };
        foreach (VoiceDial dial in VoiceDials.All)
        {
            settings = dial.Set(settings, number);
        }

        VoiceSettings safe = VoiceDials.Of(Take("1", persona: null) with { Settings = settings });

        Assert.All(VoiceDials.All, d => Assert.InRange(d.Get(safe), d.Minimum, d.Maximum));
        Assert.Equal(VoiceSettings.AnyLanguage, safe.Language);
    }

    [Fact]
    public void The_standard_settings_are_inside_the_limits_and_on_a_step()
    {
        var standard = new VoiceSettings();

        Assert.Equal(standard, VoiceDials.Of(Take("1", persona: null)));
        Assert.All(VoiceDials.All, d => Assert.Equal(0, (d.Get(standard) - d.Minimum) % d.Step));
    }

    [Fact]
    public void The_voices_of_the_others_start_with_the_same_character()
    {
        Character malin = Takes.Add(Takes.Add(s_malin, Take("1", persona: null)), Take("2", "Herald"));
        Character joel = Takes.Add(SampleBook.Character("Joel"), Take("3", persona: null));
        Character anya = Takes.Add(Takes.Add(SampleBook.Character("Anya"), Take("4", persona: null)), Take("5", persona: null));

        Assert.Equal(["2", "4", "5", "3"], Takes.Others(malin, persona: null, [joel, malin, anya]).Select(o => o.Take.Id));
        Assert.Equal(["1", "4", "5", "3"], Takes.Others(malin, "Herald", [joel, malin, anya]).Select(o => o.Take.Id));
        Assert.Empty(Takes.Others(s_malin, persona: null, [s_malin, SampleBook.Character("Kell")]));
    }

    [Fact]
    public void After_the_used_sample_goes_the_newest_one_is_used()
    {
        Character malin = Takes.Add(Takes.Add(Takes.Add(s_malin, Take("1", persona: null)), Take("2", persona: null)), Take("3", persona: null));

        Assert.Equal("2", Takes.Used(Takes.Remove(malin, "3"), persona: null)?.Id);
        Assert.Equal("3", Takes.Used(Takes.Remove(malin, "1"), persona: null)?.Id);
        Assert.Null(Takes.Used(Takes.Remove(Takes.Add(s_malin, Take("1", persona: null)), "1"), persona: null));
    }

    [Fact]
    public void A_persona_speaks_with_the_shared_voice_until_it_has_its_own()
    {
        Assert.Null(Takes.VoiceOwner(s_malin, "Herald"));
        Assert.Equal("Herald", Takes.VoiceOwner(Takes.Add(s_malin, Take("1", "Herald")), "Herald"));
        Assert.Equal("Herald", Takes.VoiceOwner(Personas.SetField(s_malin, "Herald", CharacterField.VoiceDescription, "cold"), "Herald"));
    }

    [Fact]
    public void The_samples_follow_the_name_of_the_persona_and_go_with_it()
    {
        Character malin = Personas.Rename(Takes.Add(s_malin, Take("1", "Herald")), "Herald", "Ghost");

        Assert.Equal("1", Takes.Used(malin, "Ghost")?.Id);
        Assert.Empty(Personas.Remove(malin, "Ghost").Voices);
    }

    [Fact]
    public void The_narrator_has_calm_words_and_each_text_fits_in_the_box()
    {
        Assert.Contains("They call me Malin.", Takes.SampleText("Malin"), StringComparison.Ordinal);
        Assert.DoesNotContain("They call me", Takes.SampleText("Narrator"), StringComparison.Ordinal);
        string[] texts = [Takes.SampleText(new string('x', 500)), Takes.SampleText("Narrator"), Takes.RainbowPassage];
        Assert.All(texts, t => Assert.InRange(t.Length, 100, 300));
    }

    [Fact]
    public void A_profile_without_a_voice_description_gives_one_from_what_it_has()
    {
        Assert.Equal("A clear and natural voice: Female.", Takes.DescriptionOf(s_malin, persona: null));
        Assert.Equal("A clear and natural adult voice.", Takes.DescriptionOf(Character.Named("X"), persona: null));
        Character old = Personas.SetField(s_malin, persona: null, CharacterField.SpeakingStyle, "Swears often");
        Assert.Equal("A clear and natural voice: Female.", Takes.DescriptionOf(old, persona: null));
        Character malin = Personas.SetField(s_malin, persona: null, CharacterField.VoiceDescription, new string('a', 2000));
        Assert.Equal(1000, Takes.DescriptionOf(malin, "Herald").Length);
    }
}
