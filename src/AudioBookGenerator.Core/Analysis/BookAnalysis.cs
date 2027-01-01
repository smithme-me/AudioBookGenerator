using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>
/// Finds the characters of the books and writes their profiles. Each answer is saved at once, so a run that stops continues
/// where it was. The long searches run in the background. The profiles do not, because the user can edit them at the same time.
/// </summary>
public sealed class BookAnalysis(ILanguageModel model, IProjectStore store, TimeProvider time)
{
    private const int FewestFacts = 4;

    private readonly BookReading _reading = new(model, store, time);

    /// <summary>
    /// Reads the chapters, and then writes a profile for each character that has new facts. The facts come from every book of
    /// the project.
    /// </summary>
    public async Task<AnalysisResult> RunAsync(AnalysisRequest request, Action<AnalysisProgress> report, CancellationToken cancellationToken)
    {
        int failed = await _reading.ReadAsync(request, report, cancellationToken);
        IReadOnlyList<Sighting> sightings = await _reading.GetSightingsAsync(request.Project, cancellationToken);
        IReadOnlyList<CastMember> cast = await Task.Run(() => Cast.Join(sightings), cancellationToken);
        string[] names = [.. cast.Select(m => m.Name)];
        if (request.Characters is { } chosen)
        {
            cast = [.. cast.Where(m => chosen.Any(c => Names.AreSameCharacter(c.Name, c.Keys, m.Name, m.Aliases)))];
        }

        // The user can choose a character with few facts, and then gets the profile.
        Func<CastMember, bool> hasEnough = request.Characters is null ? m => m.Facts.Count >= FewestFacts : m => m.Facts.Count > 0;
        IReadOnlyList<string> written = await WriteProfilesAsync(request, [.. cast.Where(hasEnough)], names, report, cancellationToken);
        return new AnalysisResult(written, [.. cast.Where(m => !hasEnough(m)).Select(m => m.Name)], failed);
    }

    /// <summary>True when a run read the chapter as it is now; a corrected chapter is new.</summary>
    public bool IsRead(string project, Book book, ChapterText chapter) => _reading.IsRead(project, book, chapter);

    /// <summary>
    /// False for a profile from an older version: without a species, which made a person of each animal, or without the parts of
    /// the voice.
    /// </summary>
    private static bool IsComplete(Character character) => character.Get(CharacterField.Species).Length > 0 && character.Voice is not null;

    private async Task<IReadOnlyList<string>> WriteProfilesAsync(
        AnalysisRequest request,
        IReadOnlyList<CastMember> cast,
        IReadOnlyCollection<string> names,
        Action<AnalysisProgress> report,
        CancellationToken cancellationToken)
    {
        string project = request.Project;
        var written = new List<string>();
        for (int i = 0; i < cast.Count; i++)
        {
            CastMember member = cast[i];

            if (SavedOf(member) is { } known && known.Facts.SequenceEqual(member.Facts) && IsComplete(known))
            {
                Character current = known with { Chapters = member.Chapters, Scenes = Cast.JoinScenes(known, member) };
                await Saving.RunAsync(() => store.SaveCharacter(project, current), time, cancellationToken);
                continue;
            }

            report(new AnalysisProgress(AnalysisStage.Writing, i + 1, cast.Count, member.Name));

            string? ownId = SavedOf(member)?.Id;
            Character[] others = [.. store.GetCharacters(project).Where(c => c.Id != ownId)];
            WrittenProfile profile = await WriteProfileAsync(request.Server, member, others, cancellationToken);

            // Read again: the user can edit the profile while the model writes.
            string name = member.Name;
            await Saving.RunAsync(
                () =>
                {
                    Character? saved = SavedOf(member);
                    name = store.SaveCharacter(project, Cast.Update(saved, member, profile)).Name;
                },
                time,
                cancellationToken);

            written.Add(name);
        }

        return written;

        Character? SavedOf(CastMember member) => Names.FindSaved(store.GetCharacters(project), member.Name, member.Aliases, names);
    }

    /// <summary>Only a character that the book changes gets the second question.</summary>
    private async Task<WrittenProfile> WriteProfileAsync(
        ModelServer server, CastMember member, IReadOnlyList<Character> others, CancellationToken cancellationToken)
    {
        WrittenProfile profile =
            await Questions.AskAsync(model, server, Prompts.ForProfile(member, others), Answers.ReadProfile, cancellationToken);

        if (member.Chapters.Count == 0 || member.Facts.All(f => f.Field != CharacterField.Changes))
        {
            return profile;
        }

        ModelQuestion question = Prompts.ForPersonas(member, profile.Fields);
        return profile with { Personas = await Questions.AskAsync(model, server, question, Read, cancellationToken) };

        IReadOnlyList<Persona> Read(string json) => Answers.ReadPersonas(json, member.Chapters);
    }
}
