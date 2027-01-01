using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>Who has a line in the graph of the voices, and in which chapters.</summary>
public sealed class VoiceLanesTests
{
    private static readonly VoiceTake s_take = new("take", Persona: null, "A voice.", "Hello.", IsUsed: true);

    private static Character Voiced(string name) => SampleBook.Character(name) with { Voices = [s_take] };

    private static ToldChapter Told(string title, string text, string teller) =>
        new(SampleBook.Chapter(title), Quotes.Normalize(text), new Narrator(teller, Persona: null));

    private static NamedCharacter Named(string name, int count, params string[] keys)
    {
        var cast = new CastName(name, [name, .. keys], [], IsAnimal: false, count);
        return new NamedCharacter(cast, new HashSet<ChapterRef> { SampleBook.Chapter("Chapter 1") }, count > 4 ? Importance.Main : Importance.Side);
    }

    [Fact]
    public void The_narrator_is_first_then_the_voices_and_then_the_characters_without_one()
    {
        Character[] characters = [SampleBook.Character("Mac"), Voiced("Joel"), Voiced("Other man")];

        IReadOnlyList<VoiceLane> lanes = VoiceLanes.Of(characters, [Told("Chapter 1", "Mac saw a man.", "Narrator")], []);

        Assert.Equal([("Narrator", false), ("Joel", true), ("Mac", false)], lanes.Select(l => (l.Name, l.HasVoice)));
        Assert.Equal([true, true, false], lanes.Select(l => l.IsInUse));
    }

    [Fact]
    public void The_characters_of_the_books_follow_with_the_most_important_one_first()
    {
        Character[] characters = [SampleBook.Character("Mac"), Voiced("Kellan")];

        NamedCharacter[] named = [Named("Bea", 4), Named("Kell", 9, "Kellan"), Named("Mac", 5), Named("Joel", 7)];

        IReadOnlyList<VoiceLane> lanes = VoiceLanes.Of(characters, [], named);

        Assert.Equal(["Narrator", "Kellan", "Joel", "Mac", "Bea"], lanes.Select(l => l.Name));
        Assert.Equal([false, true, false, true, false], lanes.Select(l => l.HasProfile));
        Assert.Equal([null, "Kell", "Joel", "Mac", "Bea"], lanes.Select(l => l.InBooks?.Cast.Name));
        Assert.Equal([SampleBook.Chapter("Chapter 1")], lanes[2].Chapters);
    }

    [Fact]
    public void Without_a_character_or_a_chapter_the_narrator_is_there() =>
        Assert.Equal("Narrator", Assert.Single(VoiceLanes.Of([], [], [])).Name);

    [Fact]
    public void A_character_that_tells_a_chapter_has_a_line_before_it_has_a_voice()
    {
        IReadOnlyList<VoiceLane> lanes = VoiceLanes.Of([SampleBook.Character("Mac")], [Told("Chapter 1", "I walked.", "Mac")], []);

        Assert.Equal(("Mac", false), (lanes[1].Name, lanes[1].HasVoice));
        Assert.Equal([SampleBook.Chapter("Chapter 1")], lanes[1].Chapters);
    }

    [Fact]
    public void A_character_is_in_the_chapters_with_its_name_or_with_a_note()
    {
        Character mac = Voiced("Mac") with { Chapters = [SampleBook.Chapter("Chapter 3")] };

        ToldChapter[] chapters =
        [
            Told("Chapter 1", "\u201cMac!\u201d he said.", "Narrator"),
            Told("Chapter 2", "The machine stopped.", "Narrator"),
            Told("Chapter 3", "She walked.", "Narrator"),
        ];

        VoiceLane lane = VoiceLanes.Of([mac], chapters, [])[1];

        Assert.Equal(["Chapter 1", "Chapter 3"], lane.Chapters.Select(c => c.Chapter).Order(StringComparer.Ordinal));
    }
}
