namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Cuts a chapter at its quotation marks. Nothing else can change the words that the audiobook says.</summary>
public static class Dialogue
{
    private const string SingleMarks = "'\u2019";

    private static readonly (char Open, char Close)[] s_marks = [('\u201c', '\u201d'), ('"', '"'), ('\u2018', '\u2019'), ('\'', '\'')];

    public static IReadOnlyList<DialoguePart> Split(string text)
    {
        (char open, char close) = MarksOf(text);
        var parts = new List<DialoguePart>();
        foreach (string paragraph in text.Split("\n\n", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            int before = parts.Count;
            AddParagraph(parts, paragraph, open, close);
            if (parts.Count > before)
            {
                parts[^1] = parts[^1] with { EndsParagraph = true };
            }
        }

        return parts;
    }

    /// <summary>A paragraph that ends inside a quote is right: the same person goes on in the next paragraph.</summary>
    private static void AddParagraph(List<DialoguePart> parts, string paragraph, char open, char close)
    {
        int start = 0;
        bool isSpeech = false;
        for (int i = 0; i < paragraph.Length; i++)
        {
            if (isSpeech ? IsEnd(paragraph, i, close) : IsStart(paragraph, i, open))
            {
                Add(parts, paragraph[start..i], isSpeech);
                isSpeech = !isSpeech;
                start = i + 1;
            }
        }

        Add(parts, paragraph[start..], isSpeech);
    }

    private static void Add(List<DialoguePart> parts, string text, bool isSpeech)
    {
        // A comma between two quotes, or a line of stars, has no sound.
        if (text.Any(char.IsLetterOrDigit))
        {
            string words = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            parts.Add(new DialoguePart(words, isSpeech, EndsParagraph: false));
        }
    }

    /// <summary>A straight mark is the same at both ends of a quote, and an apostrophe is inside or after a word.</summary>
    private static bool IsStart(string text, int position, char open)
    {
        bool isAfterWord = position > 0 && char.IsLetterOrDigit(text[position - 1]);
        bool isBeforeSpace = position + 1 == text.Length || char.IsWhiteSpace(text[position + 1]);
        return text[position] == open && !isAfterWord && !isBeforeSpace;
    }

    /// <summary>A single mark is also an apostrophe, as in "don't", "the scouts' law" and "runnin' away".</summary>
    private static bool IsEnd(string text, int position, char close)
    {
        if (text[position] != close || !SingleMarks.Contains(close, StringComparison.Ordinal))
        {
            return text[position] == close;
        }

        bool isBeforeLetter = position + 1 < text.Length && char.IsLetterOrDigit(text[position + 1]);
        bool isAfterShortForm = position > 0 && text[position - 1] is ('s' or 'n');
        return !isBeforeLetter && !isAfterShortForm;
    }

    /// <summary>
    /// The marks that start the most quotes, or the first one: a book with single marks has double ones inside its quotes.
    /// </summary>
    private static (char Open, char Close) MarksOf(string text) => s_marks.MinBy(m =>
    {
        int[] starts = [.. Enumerable.Range(0, text.Length).Where(i => IsStart(text, i, m.Open))];
        return (-starts.Length, starts.FirstOrDefault());
    });
}
