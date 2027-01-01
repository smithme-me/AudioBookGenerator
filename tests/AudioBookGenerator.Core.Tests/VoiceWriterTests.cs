using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Tests;

public sealed class VoiceWriterTests
{
    [Fact]
    public void Each_part_becomes_a_sentence()
    {
        var voice = new VoiceTraits
        {
            Gender = VoiceGender.Male,
            Age = 70,
            Accent = " Scottish. ",
            Mood = "weary",
            Details = "It has a slight lisp. ",
            Levels = new Dictionary<VoiceQuality, int>
            {
                [VoiceQuality.Pitch] = 0,
                [VoiceQuality.Breath] = 2,
                [VoiceQuality.Nasality] = 99,
                [VoiceQuality.Speed] = 1,
            },
        };

        Assert.Equal(
            "A male voice, 70 years old. The accent is Scottish. The voice is very low-pitched and very nasal. It speaks slowly. "
            + "The mood is weary. It has a slight lisp.",
            VoiceWriter.Describe(voice));
    }

    [Theory]
    [InlineData(VoiceKind.Person, "")]
    [InlineData(VoiceKind.Machine, "An artificial voice of a machine.")]
    [InlineData(VoiceKind.Creature, "A voice of a creature, not of a person.")]
    [InlineData(VoiceKind.None, "")]
    public void The_speaker_alone_is_enough_for_all_but_a_person(VoiceKind kind, string expected) =>
        Assert.Equal(expected, VoiceWriter.Describe(new VoiceTraits { Kind = kind }));

    [Fact]
    public void Each_quality_has_its_own_words_for_the_5_levels()
    {
        Assert.Equal(Enum.GetValues<VoiceQuality>(), VoiceFacet.All.Select(f => f.Quality));
        Assert.All(VoiceFacet.All, f => Assert.Equal(VoiceFacet.Highest + 1, f.Words.Distinct().Count()));
    }
}
