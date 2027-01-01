using System.Text.RegularExpressions;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>Puts the rephrases into a text for the speech model. Only whole words change, and a new spelling is not changed again.</summary>
internal sealed class Rephraser
{
    private const string PartOfWord = @"[\p{L}\p{M}\p{N}]";

    /// <summary>A piece of text needs less than a millisecond.</summary>
    private static readonly TimeSpan s_longestSearch = TimeSpan.FromSeconds(5);

    private readonly Rephrase[] _rephrases;
    private readonly Regex? _words;

    public Rephraser(IEnumerable<Rephrase> rephrases)
    {
        // "Lead pipe" must win from "lead".
        _rephrases =
        [
            .. rephrases.Where(r => !string.IsNullOrWhiteSpace(r.Text) && !string.IsNullOrWhiteSpace(r.Spoken))
                .OrderByDescending(r => r.Text.Length),
        ];

        if (_rephrases.Length > 0)
        {
            string choices = string.Join('|', _rephrases.Select(r => $"({ChoiceOf(r.Text)})"));
            _words = new Regex($"(?<!{PartOfWord})(?:{choices})(?!{PartOfWord})", RegexOptions.CultureInvariant, s_longestSearch);
        }
    }

    public string Apply(string text) => _words is null ? text : _words.Replace(text, SpokenFor);

    private string SpokenFor(Match match) => _rephrases.Where((_, i) => match.Groups[i + 1].Success).First().Spoken.Trim();

    /// <summary>A capital letter in the words means a name: "Job" is not "job", but a heading can have "JOB".</summary>
    private static string ChoiceOf(string text) =>
        text.Any(char.IsUpper) ? $"{PatternOf(text)}|{PatternOf(text.ToUpperInvariant())}" : $"(?i:{PatternOf(text)})";

    private static string PatternOf(string text)
    {
        IEnumerable<string> words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Regex.Escape);

        // A book has curly apostrophes, and a keyboard types straight ones.
        return string.Join(@"\s+", words).Replace("\u2019", "'", StringComparison.Ordinal).Replace("'", "['\u2019]", StringComparison.Ordinal);
    }
}
