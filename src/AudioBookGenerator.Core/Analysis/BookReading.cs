using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>Lets the model read parts of the books, and saves each answer at once as notes.</summary>
internal sealed class BookReading(ILanguageModel model, IProjectStore store, TimeProvider time)
{
    private const int WordsOfAPassage = 2000;

    /// <summary>True when the model read the chapter as it is now; a corrected chapter is new.</summary>
    public bool IsRead(string project, Book book, ChapterText chapter) => BookParts.Passages([chapter], WordsOfAPassage).All(p =>
        store.GetNotes(project, book, p.Id) is not null || store.GetNotes(project, book, MarkId(p)) is not null);

    /// <summary>Gives the number of parts without an answer. A new run reads only these again.</summary>
    public async Task<int> ReadAsync(AnalysisRequest request, Action<AnalysisProgress> report, CancellationToken cancellationToken)
    {
        IReadOnlyList<ReadingStep> steps = request.Characters is { } characters
            ? await Task.Run<ReadingStep[]>(
                () => [.. request.Books.SelectMany(b => CharacterSteps(request, b, characters))], cancellationToken)
            : await PassageStepsAsync(request, cancellationToken);

        int failed = 0;
        bool lastFailed = false;
        for (int i = 0; i < steps.Count; i++)
        {
            ReadingStep step = steps[i];
            if (store.GetNotes(request.Project, step.Book, step.NotesId) is { } saved && IsComplete(saved, step))
            {
                continue;
            }

            report(new AnalysisProgress(step.Stage, i + 1, steps.Count, step.Subject));
            try
            {
                PassageNotes notes = await step.Ask(cancellationToken);
                await Saving.RunAsync(() => store.SaveNotes(request.Project, step.Book, step.NotesId, notes), time, cancellationToken);
                lastFailed = false;
            }
            catch (DataException) when (!lastFailed && steps.Count > 1)
            {
                // One bad part does not stop a long run. Two in a row mean that the server or the model has a problem.
                failed++;
                lastFailed = true;
            }
        }

        if (request.Characters is not null && failed == 0)
        {
            await Task.Run(() => MarkAsync(request, cancellationToken), cancellationToken);
        }

        return failed;
    }

    /// <summary>What the model found in each part that it read, in the order of the books and their chapters.</summary>
    public Task<IReadOnlyList<Sighting>> GetSightingsAsync(string project, CancellationToken cancellationToken) =>
        Task.Run(() => FindSightingsAsync(project, cancellationToken), cancellationToken);

    /// <summary>Takes seconds: it looks for each character in each chapter.</summary>
    private async Task<IReadOnlyList<Sighting>> FindSightingsAsync(string project, CancellationToken cancellationToken)
    {
        var read = new List<Sighting>();
        var known = new KnownNames(SeriesCast.Join([.. store.GetBooks(project).Select(b => store.GetCast(project, b)).OfType<BookCast>()]));
        foreach (Book book in store.GetBooks(project))
        {
            BookCast? cast = store.GetCast(project, book);
            foreach (ChapterText chapter in await store.ReadChaptersAsync(project, book, cancellationToken))
            {
                IEnumerable<string> passages = BookParts.Passages([chapter], WordsOfAPassage).Select(p => p.Id);

                IEnumerable<string> cuts = (cast?.Characters ?? [])
                    .Select(c => Snippets.Of(c, cast ?? throw new InvalidOperationException("No cast."), chapter)?.Id).OfType<string>();

                read.AddRange(passages.Concat(cuts).Select(id => store.GetNotes(project, book, id)).OfType<PassageNotes>()
                    .SelectMany(n => n.Sightings).Select(known.Clean));
            }
        }

        return read;
    }

    private static bool IsComplete(PassageNotes notes, ReadingStep step) => !step.NeedsScene || notes.Sightings.All(s => s.Scene is not null);

    // The word is from an older version, so the chapters that it read stay read.
    private static string MarkId(Passage passage) => BookParts.IdOf("times" + passage.Content);

    /// <summary>The cuts are only a part of a chapter, and finding them again takes too long for a page that shows if it is read.</summary>
    private async Task MarkAsync(AnalysisRequest request, CancellationToken cancellationToken)
    {
        foreach (BookChapters part in request.Books)
        {
            foreach (string id in BookParts.Passages(part.Chapters, WordsOfAPassage).Select(MarkId)
                .Where(id => store.GetNotes(request.Project, part.Book, id) is null))
            {
                await Saving.RunAsync(() => store.SaveNotes(request.Project, part.Book, id, new PassageNotes([])), time, cancellationToken);
            }
        }
    }

    private async Task<IReadOnlyList<ReadingStep>> PassageStepsAsync(AnalysisRequest request, CancellationToken cancellationToken)
    {
        List<Sighting> known = [.. await GetSightingsAsync(request.Project, cancellationToken)];
        return [.. request.Books.SelectMany(b => BookParts.Passages(b.Chapters, WordsOfAPassage).Select(p => new ReadingStep(
            b.Book, AnalysisStage.Reading, PlaceOf(request, b, p), p.Id, token => ReadPassageAsync(request.Server, b.Book, p, known, token))))];
    }

    private async Task<PassageNotes> ReadPassageAsync(
        ModelServer server, Book book, Passage passage, List<Sighting> known, CancellationToken cancellationToken)
    {
        IReadOnlyList<Sighting> sightings = await Questions.AskAsync(
            model, server, Prompts.ForPassage(passage, Cast.Join(known)),
            json => Answers.ReadPassage(json, passage, book.Title), cancellationToken);

        known.AddRange(sightings);
        return new PassageNotes(sightings);
    }

    private IEnumerable<ReadingStep> CharacterSteps(AnalysisRequest request, BookChapters part, IReadOnlyList<CastName> characters)
    {
        BookCast cast = store.GetCast(request.Project, part.Book) ?? new BookCast("", characters);

        // Each book has its own words for a character, and the parts to read follow these words.
        IEnumerable<CastName> chosen = cast.Characters.Where(c => characters.Any(n => Names.AreSameCharacter(n.Name, n.Keys, c.Name, c.Keys)));

        return chosen.SelectMany(c => part.Chapters.Select(chapter => Snippets.Of(c, cast, chapter)).OfType<Passage>()
            .Select(p => new ReadingStep(
                part.Book,
                AnalysisStage.Reading,
                $"{PlaceOf(request, part, p)} about {c.Name}",
                p.Id,
                token => ReadCharacterAsync(request.Server, part.Book, c, cast, p, token))
            {
                NeedsScene = true,
            }));
    }

    private static string PlaceOf(AnalysisRequest request, BookChapters part, Passage passage) =>
        request.Books.Count == 1 ? passage.Chapter : $"{part.Book.Title}, {passage.Chapter}";

    private async Task<PassageNotes> ReadCharacterAsync(
        ModelServer server, Book book, CastName character, BookCast cast, Passage passage, CancellationToken cancellationToken)
    {
        Sighting sighting = await Questions.AskAsync(
            model, server, Prompts.ForCharacter(character, Mentions.In(cast, passage.Content).Where(c => c != character), passage),
            json => Answers.ReadCharacter(json, character, passage, book.Title), cancellationToken);

        return new PassageNotes([sighting]);
    }
}
