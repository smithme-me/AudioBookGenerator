using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Who has a line in the graph of the voices.</summary>
public static class VoiceLanes
{
    /// <summary>
    /// The standard narrator, then the characters with a voice sample and those that tell a chapter, and then the others, with
    /// the most important one first. The two voices for people without a profile are no characters of the story.
    /// </summary>
    /// <param name="characters">The profiles.</param>
    /// <param name="chapters">All chapters.</param>
    /// <param name="named">The characters that the books name. One with a profile has the line of its profile.</param>
    public static IReadOnlyList<VoiceLane> Of(
        IReadOnlyList<Character> characters, IReadOnlyList<ToldChapter> chapters, IReadOnlyList<NamedCharacter> named)
    {
        string[] names = [.. named.Select(n => n.Cast.Name)];
        ILookup<string?, NamedCharacter> byProfile = named.ToLookup(n => Names.FindSaved(characters, n.Cast.Name, n.Cast.Keys, names)?.Id);
        HashSet<string> tellers = [.. chapters.Select(c => c.Teller.Speaker)];

        VoiceLane[] lanes =
        [
            .. characters.Where(c => !Roles.IsStandard(c)).Select(c => new VoiceLane(
                c.Name, HasProfile: true, c.Voices.Count > 0, tellers.Contains(c.Name), ChaptersOf(c, chapters), byProfile[c.Id].FirstOrDefault())),
            .. byProfile[null].Select(n => new VoiceLane(n.Cast.Name, HasProfile: false, HasVoice: false, IsTeller: false, n.Chapters, n)),
        ];

        Character narrator = Roles.Find(Roles.Narrator, characters);
        bool hasVoice = narrator.Voices.Count > 0;
        bool isTeller = tellers.Contains(Roles.Narrator);
        return
        [
            new VoiceLane(Roles.Narrator, characters.Contains(narrator), hasVoice, isTeller, new HashSet<ChapterRef>(), InBooks: null),
            .. lanes.Where(l => l.IsInUse),
            .. lanes.Where(l => !l.IsInUse).OrderBy(l => l.InBooks is not null)
                .ThenByDescending(l => l.InBooks?.Importance).ThenByDescending(l => l.InBooks?.Cast.Count),
        ];
    }

    private static HashSet<ChapterRef> ChaptersOf(Character character, IEnumerable<ToldChapter> chapters) =>
        [.. chapters.Where(c => c.Teller.Speaker == character.Name || Roles.IsIn(character, c.Chapter, c.Words)).Select(c => c.Chapter)];
}
