using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Finds who says each quote of a chapter. The text model only gives names: the words come from the chapter file.</summary>
public sealed class ScriptWriter(ILanguageModel model, IAudioStore store)
{
    private const int WordsOfAQuestion = 1200;
    private const int PartsBefore = 8;

    /// <summary>A new version makes the model answer again for each chapter.</summary>
    private const string QuestionVersion = "1";

    private const string Rules = """
        You prepare an audiobook. You get a passage of a novel in which each quote has a number, such as [12]. Tell for each number who
        says the words.

        Rules:
        - Use only names from the list of speakers, exactly as they are there.
        - Look at the words around the quote, at who answers whom, and at who is spoken to. A person rarely answers themselves.
        - A quote can go on after a few words of narration. Then both parts have the same speaker.
        - A speaker who is not in the list, or who has no name, is "Other man" or "Other woman".
        - If a name has a persona behind it, choose the persona that fits this moment of the story.
        - Give each number once.
        """;

    /// <summary>The saved script, or a new one when the chapter or its characters changed.</summary>
    /// <exception cref="DataException">The model gave no usable answer, or a file cannot be written.</exception>
    public async Task<ChapterScript> GetAsync(
        string project,
        ChapterRef chapter,
        string text,
        IReadOnlyList<Role> roles,
        Narrator narrator,
        ModelServer server,
        CancellationToken cancellationToken)
    {
        string about = About(narrator);
        string id = IdOf(text, roles, about);
        if (store.GetScript(project, chapter) is { } saved && saved.TextId == id)
        {
            return saved;
        }

        IReadOnlyList<DialoguePart> parts = Dialogue.Split(text);
        var speakers = new Role[parts.Count];
        Array.Fill(speakers, roles.Single(r => r.Label == Roles.Narrator));
        for (int start = 0; start < parts.Count;)
        {
            int end = EndOf(parts, start);
            if (parts.Skip(start).Take(end - start).Any(p => p.IsSpeech))
            {
                ModelQuestion question = QuestionFor(parts, speakers, start, end, roles, about);
                int first = start;

                IReadOnlyDictionary<int, Role> answer =
                    await Questions.AskAsync(model, server, question, json => Read(json, parts, first, end, roles), cancellationToken);

                foreach ((int position, Role role) in answer)
                {
                    speakers[position] = role;
                }
            }

            start = end;
        }

        var script = new ChapterScript(id, Join(parts, speakers));
        store.SaveScript(project, chapter, script);
        return script;
    }

    /// <summary>The next part after a question of about the right length, at the end of a paragraph.</summary>
    private static int EndOf(IReadOnlyList<DialoguePart> parts, int start)
    {
        int words = 0;
        int end = start;
        bool isFull = false;
        while (end < parts.Count && !isFull)
        {
            words += Prose.CountWords(parts[end].Text);
            isFull = words >= WordsOfAQuestion && parts[end].EndsParagraph;
            end++;
        }

        return end;
    }

    /// <summary>Empty for the standard narrator, who is nobody in the story.</summary>
    private static string About(Narrator narrator)
    {
        string name = narrator.Speaker;
        return name == Roles.Narrator ? "" : $"{name} tells this chapter. Outside the quotes, \"I\" and \"me\" are {name}.\n";
    }

    private static ModelQuestion QuestionFor(
        IReadOnlyList<DialoguePart> parts, Role[] speakers, int start, int end, IReadOnlyList<Role> roles, string aboutNarrator)
    {
        var text = new StringBuilder("The speakers:\n");
        foreach (Role role in roles)
        {
            text.Append(CultureInfo.InvariantCulture, $"- {role.Label}: {role.About}\n");
        }

        text.Append(aboutNarrator).Append("\nJust before the passage:\n");
        for (int i = Math.Max(0, start - PartsBefore); i < start; i++)
        {
            text.Append(CultureInfo.InvariantCulture, $"{speakers[i].Label}: {parts[i].Text}\n");
        }

        text.Append("\nThe passage:\n\n");
        for (int i = start; i < end; i++)
        {
            text.Append(parts[i].IsSpeech ? $"[{i - start + 1}] \u201c{parts[i].Text}\u201d" : parts[i].Text);
            text.Append(parts[i].EndsParagraph ? "\n\n" : " ");
        }

        var saying = JsonShape.ObjectWith(new Dictionary<string, JsonShape>(StringComparer.Ordinal)
        {
            ["quote"] = JsonShape.Number,
            ["speaker"] = JsonShape.OneOf([.. roles.Select(r => r.Label)]),
        });

        var shape = new Dictionary<string, JsonShape>(StringComparer.Ordinal) { ["speakers"] = JsonShape.ListOf(saying) };
        return new ModelQuestion(ModelJob.FindSpeakers, Rules, text.ToString(), "speakers", JsonShape.ObjectWith(shape));
    }

    /// <summary>The role at each position. A few quotes without an answer are read by the narrator.</summary>
    private static Dictionary<int, Role> Read(string json, IReadOnlyList<DialoguePart> parts, int start, int end, IReadOnlyList<Role> roles)
    {
        SpeakersAnswer answer = Answers.Parse(() => JsonSerializer.Deserialize(json, AnswerJson.Default.SpeakersAnswer));
        var found = new Dictionary<int, Role>();
        foreach (SpeakersAnswer.Saying? saying in answer.Speakers ?? [])
        {
            int position = start + (saying?.Quote ?? 0) - 1;
            bool isAsked = position >= start && position < end && parts[position].IsSpeech;
            if (isAsked && roles.FirstOrDefault(r => r.Label == saying?.Speaker) is { } role)
            {
                found.TryAdd(position, role);
            }
        }

        int asked = parts.Skip(start).Take(end - start).Count(p => p.IsSpeech);
        return found.Count * 2 >= asked
            ? found
            : throw new DataException("The model did not find the speakers of a passage. Try again, or try another model.", innerException: null);
    }

    /// <summary>One line for the parts of a paragraph that follow each other with the same voice, so that the speech flows.</summary>
    private static List<ScriptLine> Join(IReadOnlyList<DialoguePart> parts, Role[] speakers)
    {
        var lines = new List<ScriptLine>();
        for (int i = 0; i < parts.Count; i++)
        {
            (string text, bool endsParagraph, Role role) = (parts[i].Text, parts[i].EndsParagraph, speakers[i]);
            bool goesOn = lines.Count > 0 && !lines[^1].EndsParagraph && (lines[^1].Speaker, lines[^1].Persona) == (role.Speaker, role.Persona);
            if (goesOn)
            {
                lines[^1] = lines[^1] with { Text = $"{lines[^1].Text} {text}", EndsParagraph = endsParagraph };
            }
            else
            {
                lines.Add(new ScriptLine(text, role.Speaker, role.Persona, endsParagraph));
            }
        }

        return lines;
    }

    private static string IdOf(string text, IEnumerable<Role> roles, string aboutNarrator)
    {
        string content = string.Join('\n', roles.Select(r => $"{r.Label}|{r.Persona}").Prepend(QuestionVersion).Append(aboutNarrator + text));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)))[..32];
    }
}
