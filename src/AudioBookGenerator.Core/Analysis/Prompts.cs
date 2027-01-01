using System.Globalization;
using System.Text;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>The questions to the text model.</summary>
internal static class Prompts
{
    // A main character has hundreds of facts. More of the same kind only makes the answer slower.
    private const int MostFactsOfAField = 25;

    /// <summary>A voice must differ from those that the listener hears beside it, not from the whole cast.</summary>
    private const int MostOtherVoices = 12;

    private const string FieldsTitle = "\n\nThe fields:\n";

    private const string PassageRules = """
        You read one passage of a novel and record what it says about its characters.

        Rules:
        - Record each person, or creature with a personality, that has a proper name. Leave out places, groups and gods.
        - Use the fullest proper name that the passage gives. If a known character appears, use exactly the known name.
        - Put other names for the same character in aliases: only proper names, or titles with a proper name.
          Never put descriptions such as "the old man" there.
        - Record a fact only when this passage states it or clearly shows it. Never guess, and never use what you know about the book.
        - Each fact has one field, a short value in your own words, and a quote: 4 to 25 words copied exactly from the passage that prove it.
        - Looks matter most: record every detail of build, face, hair, eyes, skin, clothing and marks.
        - What a character looks like for a moment only, such as wet hair or a stance, is not a fact.
        - Record each fact once.
        - The quote must itself show the value for this character. A character who talks about a rank, a wound or a person does
          not have it: "No knight has come here for years" does not make the speaker a knight.
        - A character can be an animal or another creature. Then record its species, and its looks as they are: a beak, feathers,
          claws, a harness. Never record a human part that the passage does not name.
        - Changes that last are important. Record death, a return from death, a new role, a lost limb, a disguise and another
          personality in the field Changes.

        The fields:
        """;

    private const string CharacterRules = """
        You read cuts of a novel and record what they say about ONE character. "[...]" marks text that is left out.

        The cuts are full of other people. Before you record a fact, find the person that the sentence describes. If "he", "she"
        or a title is not surely this character, there is no fact.

        Rules:
        - Record a fact only when the text states it or clearly shows it. Never guess, and never use what you know about the book.
        - Each fact has one field, a short value in your own words, and a quote: 4 to 25 words copied exactly from the text that
          prove it. The quote must itself show the value for this character.
        - Most fields have no fact in the text. Then leave the field out; never write that something is not stated.
        - Looks matter most: record every detail of build, face, hair, eyes, skin, clothing and marks that the text gives.
        - What a character looks like or does for a moment only, such as wet hair, a stance or a climb, is not a fact.
        - A figure of speech is not a fact: a young lord who "is still testing his wings" is a human without wings.
        - Clothing is only what the character wears. "She skirted the path" does not name a skirt.
        - Record each fact once, and only the facts that help to know, draw or play this character.
        - An animal has the looks of an animal, and its species is a fact. Never record a human part that the text does not name.
        - Changes that last are important. Record death, a return from death, a new role, a lost limb, a disguise and another
          personality in the field Changes.
        - In aliases, give other proper names of this character that the text shows. Most characters have none.
        - In summary, say in 1 or 2 short sentences what this character does or what happens to them here, with the most important
          event first. If the text only mentions the character, the summary is empty.
        - In with, give the names of the characters that this character meets, talks with or fights in the text.

        The fields:
        """;

    private const string ProfileRules = """
        You write the character profile of one character from a novel. You get the facts that were found in the book.

        Rules:
        - Use only the facts, and join facts that say the same. If facts differ, use what is true for most of the book.
        - If the facts do not tell you a field, its text is empty. Never invent looks, and never write "unknown".
        - The species is never empty. It is "Human" unless a fact shows another kind; then name the kind, such as "Giant eagle".
        - The age is empty when no fact tells it or lets you estimate it. Never give an animal the age of a person.
        - For a character that is not human, describe the body of that creature in all fields, and never a person.
        - Build, face, hair, eyes, skin, clothing and marks go to an image model: short phrases with commas, only what a
          camera can see in a portrait, no actions and no names.
        - If you get the voices of other characters, they speak in the same chapters. Make this voice easy to tell from each of
          them, by its pitch, its speed or its texture. They are not facts about this character.
        """;

    private const string PersonaRules = """
        You decide if one character of a novel has more than one persona. You get the character profile, the chapters with the
        character, and the facts from the book with the number of their chapter.

        A persona is a form of the same character that stays for some time, and in which the character looks, speaks or acts in
        a different way: child and adult, before and after a death and return, a second personality in the same body, a false
        identity. These are not personas: a mood, a journey, other clothes, a wound that heals, a promotion that changes nothing else.

        Rules:
        - Most characters have one form only. Then the list is empty.
        - If there are more, give every one, also the first. Name each in 1 to 3 words, such as "Scout", "Child" or "Ghost".
        - Give the numbers of the chapters in which each persona appears. Two personas can be in the same chapter.
        - In fields, write only what is different from the profile for this persona. The text of all other fields is empty.
        - Use only the facts. The voice is the exception, by the rules below.
        - Give a voice only for a persona that sounds different, such as a child, or a character that speaks through a machine
          from then on. Else speaks is "same", and the persona has the voice of the profile. The other values then do not count.
        """;

    private static readonly JsonShape s_passageShape = PassageShape();

    private static readonly JsonShape s_characterShape = Object(
        ("aliases", JsonShape.ListOf(JsonShape.Text)), ("facts", JsonShape.ListOf(FactShape())), ("summary", JsonShape.Text),
        ("with", JsonShape.ListOf(JsonShape.Text)));

    private static readonly JsonShape s_profileShape =
        Object(("fields", TextsOf(ProfileFields.Written)), ("voice", VoiceQuestion.Shape));

    private static readonly JsonShape s_personasShape = Object(("personas", JsonShape.ListOf(Object(
        ("name", JsonShape.Text), ("chapters", JsonShape.ListOf(JsonShape.Number)),
        ("fields", TextsOf(ProfileFields.WrittenOfPersona)), ("voice", VoiceQuestion.ShapeOfPersona)))));

    public static ModelQuestion ForPersonas(CastMember member, IReadOnlyDictionary<CharacterField, string> profile)
    {
        StringBuilder text = new StringBuilder("The character: ").Append(member.Name).Append("\n\nThe profile:\n");
        foreach ((CharacterField field, string value) in profile)
        {
            text.Append(CultureInfo.InvariantCulture, $"- {field}: {value}\n");
        }

        text.Append("\nThe chapters:\n");
        List<ChapterRef> chapters = [.. member.Chapters];
        for (int i = 0; i < chapters.Count; i++)
        {
            text.Append(CultureInfo.InvariantCulture, $"{i + 1}. {chapters[i].Book}, {chapters[i].Chapter}\n");
        }

        text.Append("\nThe facts:\n");
        IEnumerable<Fact> facts = member.Facts.Where(f => ProfileFields.FromBook.Any(i => i.Field == f.Field));
        foreach (Fact fact in facts.GroupBy(f => f.Field).SelectMany(g => Spread([.. g])).OrderBy(f => chapters.IndexOf(f.Chapter)))
        {
            text.Append(CultureInfo.InvariantCulture, $"- [{chapters.IndexOf(fact.Chapter) + 1}] {fact.Field}: {fact.Value} (\"{fact.Quote}\")\n");
        }

        string rules = PersonaRules + VoiceQuestion.Rules + FieldsTitle + Describe(ProfileFields.WrittenOfPersona);
        return new ModelQuestion(ModelJob.WriteProfile, rules, text.ToString(), "personas", s_personasShape);
    }

    public static ModelQuestion ForPassage(Passage passage, IReadOnlyList<CastMember> known)
    {
        string names = string.Join("; ", known.Select(m => m.Aliases.Count == 0 ? m.Name : $"{m.Name} (also {string.Join(", ", m.Aliases)})"));
        string text = $"Known characters: {(names.Length == 0 ? "none" : names)}\n\nThe passage:\n\n{passage.Content}";
        return new ModelQuestion(ModelJob.ReadEveryWord, PassageRules + Describe(ProfileFields.FromBook), text, "passage", s_passageShape);
    }

    /// <param name="character">The character.</param>
    /// <param name="others">The other characters in the passage.</param>
    /// <param name="passage">The cuts of a chapter that are about the character.</param>
    public static ModelQuestion ForCharacter(CastName character, IEnumerable<CastName> others, Passage passage)
    {
        string[] names = [.. character.Keys.Concat(character.Titles).Where(k => k != character.Name)];
        string also = names.Length == 0 ? "" : $" (the text also says: {string.Join(", ", names)})";
        string[] present = [.. others.Select(Describe)];
        string rest = present.Length == 0 ? "not known" : string.Join(", ", present);
        string text = $"The character: {Describe(character)}{also}\nOther characters in the text: {rest}\n\nThe text:\n\n{passage.Content}";

        string rules = CharacterRules + Describe(ProfileFields.FromBook);
        return new ModelQuestion(ModelJob.ReadAboutCharacter, rules, text, "character", s_characterShape);
    }

    /// <param name="member">The character.</param>
    /// <param name="others">The saved profiles of the other characters.</param>
    public static ModelQuestion ForProfile(CastMember member, IEnumerable<Character> others)
    {
        StringBuilder text = new StringBuilder("The character: ").Append(member.Name).Append('\n');
        if (member.Aliases.Count > 0)
        {
            text.Append("Other names: ").AppendJoin(", ", member.Aliases).Append('\n');
        }

        foreach (CharacterField field in ProfileFields.FromBook.Select(f => f.Field))
        {
            Fact[] facts = [.. member.Facts.Where(f => f.Field == field)];
            foreach (Fact fact in Spread(facts))
            {
                text.Append(CultureInfo.InvariantCulture, $"- {field}: {fact.Value} (\"{fact.Quote}\")\n");
            }
        }

        string[] voices = [.. VoicesBeside(member, others)];
        if (voices.Length > 0)
        {
            text.Append("\nThe voices of other characters:\n").AppendJoin("", voices.Select(v => $"- {v}\n"));
        }

        string rules = ProfileRules + VoiceQuestion.Rules + FieldsTitle + Describe(ProfileFields.Written);
        return new ModelQuestion(ModelJob.WriteProfile, rules, text.ToString(), "profile", s_profileShape);
    }

    private static IEnumerable<string> VoicesBeside(CastMember member, IEnumerable<Character> others) => others
        .Where(c => c.Get(CharacterField.VoiceDescription).Length > 0)
        .Select(c => (Character: c, Shared: c.Chapters.Intersect(member.Chapters).Count()))
        .Where(c => c.Shared > 0)
        .OrderByDescending(c => c.Shared)
        .Take(MostOtherVoices)
        .Select(c => $"{c.Character.Name}: {c.Character.Get(CharacterField.VoiceDescription)}");

    private static JsonShape FactShape() => Object(
        ("field", JsonShape.OneOf([.. ProfileFields.FromBook.Select(f => f.Field.ToString())])),
        ("value", JsonShape.Text), ("quote", JsonShape.Text));

    private static JsonShape PassageShape()
    {
        JsonShape person = Object(("name", JsonShape.Text), ("aliases", JsonShape.ListOf(JsonShape.Text)), ("facts", JsonShape.ListOf(FactShape())));
        return Object(("characters", JsonShape.ListOf(person)));
    }

    private static JsonShape TextsOf(IEnumerable<FieldInfo> fields) =>
        Object([.. fields.Select(f => (f.Field.ToString(), JsonShape.Text))]);

    private static JsonShape Object(params (string Name, JsonShape Shape)[] properties) =>
        JsonShape.ObjectWith(properties.ToDictionary(p => p.Name, p => p.Shape, StringComparer.Ordinal));

    private static string Describe(CastName character) => character.IsAnimal ? $"{character.Name}, an animal or creature" : character.Name;

    private static string Describe(IEnumerable<FieldInfo> fields) => string.Concat(fields.Select(f => $"\n- {f.Field}: {f.Meaning}"));

    /// <summary>Facts from the start to the end of the book, not only from its start.</summary>
    private static IEnumerable<Fact> Spread(Fact[] facts)
    {
        int count = Math.Min(facts.Length, MostFactsOfAField);
        return Enumerable.Range(0, count).Select(i => facts[i * facts.Length / count]);
    }
}
