using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class AnswersTests
{
    private static readonly Passage s_passage = new("id", "Chapter 1", "Malin pushed back her \u201cshort\u201d black hair\u2014and laughed.");

    private static IReadOnlyList<Sighting> Read(string person) =>
        Answers.ReadPassage($$"""{"characters":[{{person}}]}""", s_passage, "Stone Lantern");

    private static string Person(string field, string value, string quote) =>
        $$"""{"name":"Malin","aliases":[],"facts":[{"field":"{{field}}","value":"{{value}}","quote":"{{quote}}"}]}""";

    [Fact]
    public void A_fact_has_its_quote_and_its_source()
    {
        Sighting sighting = Assert.Single(Read(Person("Hair", "short and black", "her 'short' black hair")));

        var expected = new Fact(CharacterField.Hair, "short and black", "her 'short' black hair", SampleBook.Chapter("Chapter 1"));
        Assert.Equal(expected, Assert.Single(sighting.Facts));
    }

    [Theory]
    [InlineData("Hair", "red", "her long red hair")]
    [InlineData("Hair", "black", "hair")]
    [InlineData("Hair", "black", "")]
    [InlineData("Hair", "Not described", "short black hair")]
    [InlineData("Shoes", "black", "short black hair")]
    [InlineData("VoiceDescription", "low", "short black hair")]
    [InlineData("Notes", "black", "short black hair")]
    public void A_fact_without_proof_or_a_known_field_is_dropped(string field, string value, string quote) =>
        Assert.Empty(Assert.Single(Read(Person(field, value, quote))).Facts);

    [Fact]
    public void Only_proper_names_are_aliases()
    {
        Sighting sighting = Assert.Single(Read("""{"name":"Malin","aliases":["the scout","The","Scout Malin","malin",null],"facts":[]}"""));

        Assert.Equal(["Scout Malin"], sighting.Aliases);
    }

    [Theory]
    [InlineData("""{"name":"???","aliases":[],"facts":[]}""")]
    [InlineData("""{"name":null}""")]
    [InlineData("null")]
    public void A_person_without_a_name_is_dropped(string person) => Assert.Empty(Read(person));

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("I cannot do that.")]
    [InlineData("""{"characters":"none"}""")]
    public void An_answer_in_another_form_gives_a_message(string json) =>
        Assert.Throws<DataException>(() => Answers.ReadPassage(json, s_passage, "Stone Lantern"));

    [Fact]
    public void A_profile_has_only_the_fields_with_a_text()
    {
        IReadOnlyDictionary<CharacterField, string> fields =
            Answers.ReadProfile("""
                {"fields":{"Role":" Scout ","Hair":"Unknown.","Eyes":"","Skin":null,"Notes":"x","VoiceDescription":"x","Other":"y"},
                 "voice":{"speaks":"none"}}
                """).Fields;

        Assert.Equal([KeyValuePair.Create(CharacterField.Role, "Scout")], fields);
    }

    private static WrittenProfile ReadVoice(string voice) => Answers.ReadProfile($$"""{"fields":{},"voice":{{voice}}}""");

    [Fact]
    public void A_voice_has_a_level_for_each_quality_and_a_description()
    {
        WrittenProfile profile = ReadVoice(FakeLanguageModel.Voice);

        Assert.Equal(Enum.GetValues<VoiceQuality>(), profile.Voice?.Levels.Keys.Order());
        Assert.Equal(3, profile.Voice?.Levels[VoiceQuality.Roughness]);
        Assert.Equal(FakeLanguageModel.VoiceText, profile.Fields[CharacterField.VoiceDescription]);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"speaks":"ghost"}""")]
    [InlineData("""{"speaks":"person"}""")]
    [InlineData("""{"speaks":"person","qualities":{"Pitch":"medium"}}""")]
    public void A_voice_that_is_not_complete_gives_a_message(string voice)
    {
        DataException error = Assert.Throws<DataException>(() => ReadVoice(voice));

        Assert.Contains("for the voice", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"slightly raspy\"", "\"rough\"")]
    [InlineData("\"slightly raspy\"", "null")]
    public void A_level_that_does_not_exist_gives_a_message(string level, string other) =>
        Assert.Throws<DataException>(() => ReadVoice(FakeLanguageModel.Voice.Replace(level, other, StringComparison.Ordinal)));

    [Fact]
    public void Unusual_values_of_a_voice_say_nothing()
    {
        string voice = FakeLanguageModel.Voice
            .Replace("\"female\"", "\"robot\"", StringComparison.Ordinal)
            .Replace("29", "400", StringComparison.Ordinal)
            .Replace("\"accent\":\"\"", "\"accent\":\"None.\"", StringComparison.Ordinal)
            .Replace("\"stern\"", "\"none\"", StringComparison.Ordinal);

        Assert.Equal("The voice is slightly raspy. It speaks fast.", ReadVoice(voice).Fields[CharacterField.VoiceDescription]);
    }

    [Fact]
    public void The_longest_voice_is_not_too_long_for_the_speech_server()
    {
        string details = string.Join(' ', Enumerable.Repeat("low", 400));

        string voice = FakeLanguageModel.Voice
            .Replace("\"details\":\"\"", $"\"details\":\"{details}\"", StringComparison.Ordinal)
            .Replace("\"accent\":\"\"", $"\"accent\":\"{details}\"", StringComparison.Ordinal);

        VoiceTraits? parts = ReadVoice(voice).Voice;
        Assert.NotNull(parts);
        var levels = VoiceFacet.All.ToDictionary(f => f.Quality, f => f.Words.Index().MaxBy(w => w.Item.Length).Index);

        string text = VoiceWriter.Describe(parts with { Levels = levels, Kind = VoiceKind.Creature });

        Assert.InRange(text.Length, 600, ProfileFields.LongestVoiceDescription);
        Assert.EndsWith(" low", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Personas_have_their_chapters_and_only_known_fields()
    {
        IReadOnlyList<Persona> personas = Answers.ReadPersonas(
            """
            {"personas":[
              {"name":"Scout","chapters":[2,1,1],"fields":{"Eyes":"brown","Hair":"","Background":"x"},"voice":{"speaks":"same"}},
              {"name":"Herald","chapters":[3,0,99],"fields":{"Eyes":"white"},"voice":{"speaks":"none"}},
              {"name":"herald","chapters":[1],"fields":{}},
              {"name":"Nowhere","chapters":[],"fields":{}},
              null]}
            """,
            [SampleBook.Chapter("1"), SampleBook.Chapter("2"), SampleBook.Chapter("3")]);

        Assert.Equal(["Scout", "Herald"], personas.Select(p => p.Name));
        Assert.Equal([SampleBook.Chapter("1"), SampleBook.Chapter("2")], personas[0].Chapters);
        Assert.Equal([KeyValuePair.Create(CharacterField.Eyes, "brown")], personas[0].Fields);
        Assert.Equal([SampleBook.Chapter("3")], personas[1].Chapters);
    }

    [Fact]
    public void One_persona_alone_is_the_profile_itself() =>
        Assert.Empty(Answers.ReadPersonas(
            """{"personas":[{"name":"Scout","chapters":[1],"fields":{"Eyes":"brown"},"voice":{"speaks":"same"}}]}""", [SampleBook.Chapter("1")]));
}
