using System.Text.Json;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>Reads the answers of the text model, and keeps only what they can prove.</summary>
public static class Answers
{
    private static readonly HashSet<string> s_nothing = new(StringComparer.OrdinalIgnoreCase)
    {
        "", "unknown", "not stated", "not specified", "not mentioned", "not described", "unstated", "none", "none given", "n/a",
    };

    /// <summary>A fact stays only when its quote is in the passage; a name with no letter is dropped.</summary>
    /// <exception cref="DataException">The answer is not JSON in the shape that was asked for.</exception>
    public static IReadOnlyList<Sighting> ReadPassage(string json, Passage passage, string bookTitle)
    {
        PassageAnswer answer = Parse(() => JsonSerializer.Deserialize(json, AnswerJson.Default.PassageAnswer));
        string text = Quotes.Normalize(passage.Content);
        var chapter = new ChapterRef(bookTitle, passage.Chapter);
        var sightings = new List<Sighting>();
        foreach (PassageAnswer.Person person in (answer.Characters ?? []).OfType<PassageAnswer.Person>())
        {
            string name = person.Name?.Trim() ?? "";
            if (name.Any(char.IsLetter))
            {
                IEnumerable<string> aliases = (person.Aliases ?? []).OfType<string>().Where(IsProperName);
                Fact[] facts = [.. (person.Facts ?? []).Select(f => ToFact(f, text, chapter)).OfType<Fact>()];
                sightings.Add(new Sighting(name, Names.Join(name, aliases, []), chapter, facts));
            }
        }

        return sightings;
    }

    /// <summary>What a passage says about one character, with only the facts whose quote is in it.</summary>
    /// <exception cref="DataException">The answer is not JSON in the shape that was asked for.</exception>
    public static Sighting ReadCharacter(string json, CastName character, Passage passage, string bookTitle)
    {
        CharacterAnswer answer = Parse(() => JsonSerializer.Deserialize(json, AnswerJson.Default.CharacterAnswer));
        string text = Quotes.Normalize(passage.Content);
        var chapter = new ChapterRef(bookTitle, passage.Chapter);
        IEnumerable<string> aliases = (answer.Aliases ?? []).OfType<string>().Where(a => IsProperName(a) && !character.Titles.Contains(a));
        Fact[] facts = [.. (answer.Facts ?? []).Select(f => ToFact(f, text, chapter)).OfType<Fact>()];
        IEnumerable<string> with = (answer.With ?? []).OfType<string>().Where(n => IsProperName(n) && !character.Keys.Contains(n));
        string summary = answer.Summary?.Trim() ?? "";
        return new Sighting(character.Name, Names.Join(character.Name, character.Keys, aliases), chapter, facts)
        {
            Scene = new Scene(chapter, s_nothing.Contains(summary) ? "" : summary, Names.Join(character.Name, with, []), IsEdited: false),
        };
    }

    /// <summary>The fields that have a text, and the voice. The personas are the answer to another question.</summary>
    /// <exception cref="DataException">The answer is not JSON in the shape that was asked for.</exception>
    public static WrittenProfile ReadProfile(string json)
    {
        ProfileAnswer answer = Parse(() => JsonSerializer.Deserialize(json, AnswerJson.Default.ProfileAnswer));
        VoiceTraits? voice = VoiceQuestion.Read(answer.Voice);
        return new WrittenProfile(ReadFields(answer.Fields, ProfileFields.Written, voice), voice, []);
    }

    /// <summary>Empty when the character has only one form: one persona alone is the profile itself.</summary>
    /// <param name="json">The answer.</param>
    /// <param name="chapters">The chapters in the order of their numbers in the question, which start at 1.</param>
    /// <exception cref="DataException">The answer is not JSON in the shape that was asked for.</exception>
    public static IReadOnlyList<Persona> ReadPersonas(string json, IReadOnlyList<ChapterRef> chapters)
    {
        PersonasAnswer answer = Parse(() => JsonSerializer.Deserialize(json, AnswerJson.Default.PersonasAnswer));
        var personas = new List<Persona>();
        foreach (PersonasAnswer.Form form in (answer.Personas ?? []).OfType<PersonasAnswer.Form>())
        {
            string name = form.Name?.Trim() ?? "";
            ChapterRef[] found = [.. (form.Chapters ?? []).Where(n => n > 0 && n <= chapters.Count).Distinct().Order().Select(n => chapters[n - 1])];
            if (found.Length > 0 && name.Any(char.IsLetter) && !personas.Exists(p => Names.AreSame(p.Name, name)))
            {
                VoiceTraits? voice = VoiceQuestion.Read(form.Voice);
                personas.Add(new Persona(name, ReadFields(form.Fields, ProfileFields.WrittenOfPersona, voice), found) { Voice = voice });
            }
        }

        return personas.Count > 1 ? personas : [];
    }

    private static Dictionary<CharacterField, string> ReadFields(
        Dictionary<string, string>? answer, IEnumerable<FieldInfo> infos, VoiceTraits? voice)
    {
        var fields = new Dictionary<CharacterField, string>();
        foreach (CharacterField field in infos.Select(f => f.Field))
        {
            string text = answer?.GetValueOrDefault(field.ToString())?.Trim() ?? "";
            if (!IsNothing(text))
            {
                fields[field] = text;
            }
        }

        if (voice is not null && VoiceWriter.Describe(voice) is { Length: > 0 } description)
        {
            fields[CharacterField.VoiceDescription] = description;
        }

        return fields;
    }

    /// <summary>True for a text such as "Unknown.", which a model writes where it has to leave the text empty.</summary>
    internal static bool IsNothing(string? text) => s_nothing.Contains(text?.Trim().TrimEnd('.') ?? "");

    internal static T Parse<T>(Func<T?> read)
        where T : class
    {
        try
        {
            return read() ?? throw new DataException("The model gave an empty answer.", innerException: null);
        }
        catch (JsonException ex)
        {
            throw new DataException("The model did not answer in the form that the app asked for. Try another model.", ex);
        }
    }

    private static Fact? ToFact(PassageAnswer.Statement? statement, string text, ChapterRef chapter)
    {
        string value = statement?.Value?.Trim() ?? "";
        string quote = statement?.Quote?.Trim() ?? "";
        bool isField = Enum.TryParse(statement?.Field, out CharacterField field) && ProfileFields.FromBook.Any(f => f.Field == field);
        bool isProven = !s_nothing.Contains(value) && Quotes.IsIn(quote, text);
        return isField && isProven ? new Fact(field, value, quote, chapter) : null;
    }

    /// <summary>"The innkeeper" fits more than one person, so it would join two characters.</summary>
    private static bool IsProperName(string alias) => Prose.Words(alias).Any(w => char.IsUpper(w[0]) && w is not ("The" or "A" or "An"));

    internal static string Shorten(string text, int most)
    {
        int end = text.Length <= most ? text.Length : text.LastIndexOf(' ', most);
        return text[..(end < 0 ? most : end)];
    }
}
