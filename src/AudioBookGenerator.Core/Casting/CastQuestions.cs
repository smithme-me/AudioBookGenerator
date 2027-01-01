using System.Globalization;
using System.Text;
using System.Text.Json;
using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>The questions that make a cast from the names of a book, and the reading of their answers.</summary>
internal static class CastQuestions
{
    private const string NameRules = """
        You get words from one novel that have a capital: names and titles. For each word you get the longer names in which it
        occurs, and some cuts of the text.

        Say what each word means in this novel:
        - person: one human character of the story. It can be a nickname, such as "the Fox", or a family name that is used for
          one of the family, such as "Father Miller".
        - animal: one animal or creature with this name.
        - title: a rank or a form of address, or its short form, such as Captain, Cpt, Aunt or Chief.
        - other: a place, a people, a family, an organisation, a god or a sign of the stars, a thing, a usual word, or a person from the first or last
          pages of the book, such as the author.

        The full name:
        - For a person or an animal, it is the full name of the character without a title, such as "Greg Miller". Two words for
          the same character get exactly the same full name.
        - Keep the title only if the name alone does not show who is meant: "Father Miller" and "Mother Miller".
        - For a title, it is the long form: "Captain" for Captain and also for Cpt.
        - For other words, it is empty.

        Decide from the text only. Give an entry for every word. If a word clearly means two different characters, give an entry
        for each, with two different full names.
        """;

    private const string PairRules = """
        You get pairs of names from one novel, with some cuts of the text for each name. Decide for each pair if both names mean
        the same character: a short and a long form of one name, or a nickname. The cuts with both names, if there are any, come
        first. Two members of one family are not the same character. If the text does not show it, decide by how the names are used.
        """;

    private static readonly string[] s_kinds = ["person", "animal", "title", "other"];

    private static readonly JsonShape s_pairsShape = JsonShape.ObjectWith(new Dictionary<string, JsonShape>(StringComparer.Ordinal)
    {
        ["pairs"] = JsonShape.ListOf(JsonShape.ObjectWith(new Dictionary<string, JsonShape>(StringComparer.Ordinal)
        {
            ["number"] = JsonShape.Number,
            ["same"] = JsonShape.OneOf(["yes", "no"]),
        })),
    });

    public static ModelQuestion ForNames(IReadOnlyList<NameUse> uses)
    {
        var text = new StringBuilder();
        foreach (NameUse use in uses)
        {
            text.Append(CultureInfo.InvariantCulture, $"{use.Word} ({use.Count} times");
            string[] forms = [.. use.Forms.Where(f => f != use.Word)];
            text.Append(forms.Length == 0 ? ")\n" : $"; also as: {string.Join(", ", forms)})\n");
            AppendCuts(text, use.Samples);
        }

        var entry = JsonShape.ObjectWith(new Dictionary<string, JsonShape>(StringComparer.Ordinal)
        {
            ["word"] = JsonShape.OneOf([.. uses.Select(u => u.Word)]),
            ["kind"] = JsonShape.OneOf(s_kinds),
            ["fullName"] = JsonShape.Text,
        });

        var shape = JsonShape.ObjectWith(new Dictionary<string, JsonShape>(StringComparer.Ordinal) { ["names"] = JsonShape.ListOf(entry) });
        return new ModelQuestion(ModelJob.FindCharacters, NameRules, text.ToString(), "names", shape);
    }

    /// <param name="pairs">The names.</param>
    /// <param name="together">For each pair, cuts of the text with both names.</param>
    public static ModelQuestion ForPairs(IReadOnlyList<(NameUse First, NameUse Second)> pairs, IReadOnlyList<IReadOnlyList<string>> together)
    {
        var text = new StringBuilder();
        for (int i = 0; i < pairs.Count; i++)
        {
            (NameUse first, NameUse second) = pairs[i];
            text.Append(CultureInfo.InvariantCulture, $"{i + 1}. {first.Word} ({first.Count} times) and {second.Word} ({second.Count} times)\n");
            AppendCuts(text, together[i]);
            AppendCuts(text, first.Samples);
            AppendCuts(text, second.Samples);
        }

        return new ModelQuestion(ModelJob.FindCharacters, PairRules, text.ToString(), "pairs", s_pairsShape);
    }

    /// <summary>Only words that were in the question; a character without a usable full name gets the word itself.</summary>
    public static IReadOnlyList<NameMeaning> ReadNames(string json, IReadOnlyList<NameUse> uses)
    {
        NamesAnswer answer = Answers.Parse(() => JsonSerializer.Deserialize(json, AnswerJson.Default.NamesAnswer));
        HashSet<string> words = [.. uses.Select(u => u.Word)];
        return [.. (answer.Names ?? []).OfType<NamesAnswer.Entry>().Where(e => words.Contains(e.Word ?? "")).Select(ToMeaning).Distinct()];
    }

    /// <summary>The positions of the pairs that are one character.</summary>
    public static IReadOnlyList<int> ReadPairs(string json, int count)
    {
        PairsAnswer answer = Answers.Parse(() => JsonSerializer.Deserialize(json, AnswerJson.Default.PairsAnswer));
        IEnumerable<int> same = (answer.Pairs ?? []).OfType<PairsAnswer.Pair>().Where(p => p.Same == "yes").Select(p => p.Number - 1);
        return [.. same.Where(i => i >= 0 && i < count)];
    }

    private static NameMeaning ToMeaning(NamesAnswer.Entry entry)
    {
        string word = entry.Word ?? "";
        string full = entry.FullName?.Trim() ?? "";
        NameKind kind = Enum.TryParse(entry.Kind, ignoreCase: true, out NameKind read) ? read : NameKind.Other;
        return new NameMeaning(word, kind, full.Any(char.IsLetter) && !Names.AreSame(full, word) ? full : word);
    }

    private static void AppendCuts(StringBuilder text, IReadOnlyList<string> samples)
    {
        foreach (string sample in samples)
        {
            text.Append("- ").Append(sample).Append('\n');
        }
    }
}
