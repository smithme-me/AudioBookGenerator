using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>
/// Makes one audio file for each chapter, from the chapter file, the character profiles and the voice samples. Each step is
/// saved, so a run that stops continues where it was, and a new voice changes only its own lines.
/// </summary>
public sealed class AudiobookMaker(DataClients data, SpeechHost host, IPrograms programs)
{
    /// <summary>The server speaks this many lines at the same time.</summary>
    private const int Workers = 6;

    /// <summary>A provider on the internet refuses more.</summary>
    private const int RemoteWorkers = 2;

    private readonly ScriptWriter _writer = new(new SharedCardModel(data.Model, host), data.Audio);
    private readonly VoiceMaker _voices = new(data, host);
    private readonly VoiceReader _reader = new(data.Speech);
    private readonly AudioConverter _converter = new(programs);

    /// <exception cref="DataException">A server gave no usable answer, a file cannot be written, or ffmpeg is missing.</exception>
    public async Task<AudiobookResult> RunAsync(AudiobookRequest request, Action<AudiobookProgress> report, CancellationToken cancellationToken)
    {
        // Before the work of hours, not after it.
        if (request.Format != AudioFormat.Wav && !await _converter.IsInstalledAsync(cancellationToken))
        {
            string type = request.Format.ToString().ToUpperInvariant();
            throw new DataException(
                $"{type} files need the program ffmpeg, which is not installed. Choose WAV on the tab Audio of the settings, or install ffmpeg.",
                innerException: null);
        }

        IReadOnlyList<NarratedChapter> chapters = await WriteScriptsAsync(request, report, cancellationToken);
        IReadOnlyList<string> newVoices = await MakeVoicesAsync(request, chapters, report, cancellationToken);

        var files = new List<string>();
        bool isConverted = true;
        foreach (NarratedChapter narrated in chapters)
        {
            ChapterRef chapter = narrated.Chapter;
            IReadOnlyList<SpokenLine> lines = Prepare(request.Project, narrated);
            await SpeakAsync(request, chapter, lines, report, cancellationToken);
            await Task.Run(() => JoinLines(request.Project, chapter, lines), cancellationToken);
            isConverted &= await ConvertAsync(request.Project, chapter, request.Format, cancellationToken);
            data.Audio.DeleteOtherLines(request.Project, chapter, lines.Select(l => l.Id).ToHashSet(StringComparer.Ordinal));
            files.Add(data.Audio.FindAudio(request.Project, chapter) ?? "");
        }

        return new AudiobookResult(files, newVoices, isConverted);
    }

    private async Task<IReadOnlyList<NarratedChapter>> WriteScriptsAsync(
        AudiobookRequest request, Action<AudiobookProgress> report, CancellationToken cancellationToken)
    {
        IReadOnlyList<Character> characters = data.Projects.GetCharacters(request.Project);
        var chapters = new List<NarratedChapter>();
        for (int i = 0; i < request.Chapters.Count; i++)
        {
            (string title, string text) = request.Chapters[i];
            report(new AudiobookProgress(AudiobookStage.Script, i + 1, request.Chapters.Count, title));
            var chapter = new ChapterRef(request.Book.Title, title);
            Narrator narrator = Narrators.Of(chapter, characters);
            IReadOnlyList<Role> roles = Roles.In(chapter, text, narrator, characters);

            ChapterScript script =
                await _writer.GetAsync(request.Project, chapter, text, roles, narrator, request.Model, cancellationToken);

            chapters.Add(new NarratedChapter(chapter, Narrators.Apply(script, narrator), narrator));
        }

        return chapters;
    }

    private async Task<IReadOnlyList<string>> MakeVoicesAsync(
        AudiobookRequest request, IReadOnlyList<NarratedChapter> chapters, Action<AudiobookProgress> report, CancellationToken cancellationToken)
    {
        IReadOnlyList<Character> characters = data.Projects.GetCharacters(request.Project);

        // The narrator says the title, also in a chapter that is only speech.
        IEnumerable<(string Speaker, string? Persona)> speakers =
            chapters.SelectMany(c => c.Script.Lines.Select(l => (l.Speaker, l.Persona)).Prepend((c.Narrator.Speaker, c.Narrator.Persona)));

        (string Name, string? Persona)[] missing =
        [
            .. speakers.Distinct()
                .Select(s => (Character: Roles.Find(s.Speaker, characters), s.Persona))
                .Select(s => s with { Persona = Takes.VoiceOwner(s.Character, s.Persona) })
                .Where(s => Takes.Used(s.Character, s.Persona) is null)
                .Select(s => (s.Character.Name, s.Persona))
                .Distinct(),
        ];

        for (int i = 0; i < missing.Length; i++)
        {
            (string name, string? persona) = missing[i];
            var progress = new AudiobookProgress(AudiobookStage.Voices, i + 1, missing.Length, name);
            report(progress);
            Character character = Roles.Find(name, data.Projects.GetCharacters(request.Project));
            if (character.Id.Length == 0)
            {
                character = data.Projects.SaveCharacter(request.Project, character);
            }

            var sample = new SampleRequest(Takes.SampleText(name), Seed: null);
            VoiceTake take = await _voices.MakeAsync(request.Speech, request.Project, character, persona, sample, Starting, cancellationToken);

            // Read again: the user can edit the profile while the server starts.
            Character current = Roles.Find(name, data.Projects.GetCharacters(request.Project));
            data.Projects.SaveCharacter(request.Project, Takes.Add(current, take));

            void Starting() => report(progress with { Stage = AudiobookStage.Starting });
        }

        return [.. missing.Select(m => m.Persona is null ? m.Name : $"{m.Name} ({m.Persona})")];
    }

    /// <summary>The title, and then the script, in pieces that the speech model can say well.</summary>
    private List<SpokenLine> Prepare(string project, NarratedChapter narrated)
    {
        (ChapterRef chapter, ChapterScript script, Narrator narrator) = narrated;
        IReadOnlyList<Character> characters = data.Projects.GetCharacters(project);
        var rephraser = new Rephraser(data.Projects.GetRephrases(project));
        var clips = new Dictionary<string, VoiceClip>(StringComparer.Ordinal);
        var lines = new List<SpokenLine>();

        // Most chapter files start with their heading.
        bool hasTitle = script.Lines.Count > 0 && chapter.Chapter.Contains(script.Lines[0].Text.TrimEnd('.'), StringComparison.OrdinalIgnoreCase);
        if (!hasTitle)
        {
            Add(new ScriptLine(chapter.Chapter, narrator.Speaker, narrator.Persona, EndsParagraph: true), isTitle: true);
        }

        for (int i = 0; i < script.Lines.Count; i++)
        {
            Add(script.Lines[i], i == 0 && hasTitle);
        }

        return lines;

        void Add(ScriptLine line, bool isTitle)
        {
            Character character = Roles.Find(line.Speaker, characters);

            VoiceTake take = Takes.Used(character, Takes.VoiceOwner(character, line.Persona))
                ?? throw new DataException($"{character.Name} has no voice sample. Make one on the Characters page.", innerException: null);

            if (!clips.TryGetValue(take.Id, out VoiceClip? clip))
            {
                clip = new VoiceClip(data.Audio.ReadTake(project, character.Id, take.Id), take.Text);
                clips[take.Id] = clip;
            }

            VoiceSettings settings = VoiceDials.Of(take);
            int pause = PauseAfter(line, isTitle, settings);

            // Cut first: a new rephrase then speaks only the pieces with its words again.
            string[] pieces = [.. Sentences.Cut(line.Text, settings.LongestPiece).Select(rephraser.Apply)];
            for (int i = 0; i < pieces.Length; i++)
            {
                var silence = TimeSpan.FromMilliseconds(i == pieces.Length - 1 ? pause : settings.PauseInLine);
                lines.Add(new SpokenLine(IdOf(take, settings, pieces[i]), clip, settings, pieces[i], silence));
            }
        }
    }

    private async Task SpeakAsync(
        AudiobookRequest request,
        ChapterRef chapter,
        IReadOnlyList<SpokenLine> lines,
        Action<AudiobookProgress> report,
        CancellationToken cancellationToken)
    {
        SpokenLine[] missing = [.. lines.DistinctBy(l => l.Id).Where(l => data.Audio.GetLine(request.Project, chapter, l.Id) is null)];
        if (missing.Length == 0)
        {
            return;
        }

        var progress = new AudiobookProgress(AudiobookStage.Speech, 1, missing.Length, chapter.Chapter);
        SpeechEndpoint server = await host.EnsureAsync(request.Speech, SpeechKind.Clone, Starting, cancellationToken);

        report(progress);
        int done = 0;
        var queue = new ConcurrentQueue<SpokenLine>(missing);
        await Task.WhenAll(Enumerable.Range(0, server.IsRemote ? RemoteWorkers : Workers).Select(_ => WorkAsync()));

        void Starting() => report(progress with { Stage = AudiobookStage.Starting });

        async Task WorkAsync()
        {
            while (!cancellationToken.IsCancellationRequested && queue.TryDequeue(out SpokenLine? line))
            {
                try
                {
                    byte[] sound = await _reader.SayAsync(server, line.Voice, line.Settings, line.Text, cancellationToken);
                    data.Audio.SaveLine(request.Project, chapter, line.Id, sound);
                }
                catch
                {
                    // The other workers finish their line, which stays for the next run.
                    queue.Clear();
                    throw;
                }

                report(progress with { Step = Math.Min(Interlocked.Increment(ref done) + 1, missing.Length) });
            }

            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    private void JoinLines(string project, ChapterRef chapter, IReadOnlyList<SpokenLine> lines)
    {
        var sounds = new Dictionary<string, Wave>(StringComparer.Ordinal);
        foreach (SpokenLine line in lines.DistinctBy(l => l.Id))
        {
            byte[] file = data.Audio.GetLine(project, chapter, line.Id)
                ?? throw new DataException("A spoken line is gone. Start again.", innerException: null);

            sounds[line.Id] = Wave.Read(file).Polish(line.Settings.Volume).AtPace(line.Settings.Pace);
        }

        data.Audio.SaveAudio(project, chapter, Wave.Join([.. lines.Select(l => (sounds[l.Id], l.Pause))]).ToFile());
    }

    /// <summary>False when it is not possible: the WAV file stays.</summary>
    private async Task<bool> ConvertAsync(string project, ChapterRef chapter, AudioFormat format, CancellationToken cancellationToken)
    {
        if (format == AudioFormat.Wav)
        {
            return true;
        }

        int track = data.Projects.GetChapterTitles(project, new Book(chapter.Book)).TakeWhile(t => t != chapter.Chapter).Count() + 1;

        string[] tags = [$"title={chapter.Chapter}", $"album={chapter.Book}", "track=" + track.ToString(CultureInfo.InvariantCulture)];
        string wav = data.Audio.AudioFile(project, chapter, AudioFormat.Wav);
        string file = data.Audio.AudioFile(project, chapter, format);

        bool isConverted = await _converter.ConvertAsync(wav, file, format, tags, cancellationToken);
        if (isConverted)
        {
            data.Audio.DeleteWav(project, chapter, format);
        }

        return isConverted;
    }

    private sealed record NarratedChapter(ChapterRef Chapter, ChapterScript Script, Narrator Narrator);

    private static int PauseAfter(ScriptLine line, bool isTitle, VoiceSettings settings)
    {
        if (isTitle)
        {
            return settings.PauseAfterTitle;
        }

        return line.EndsParagraph ? settings.PauseAfterParagraph : settings.PauseAfterLine;
    }

    private static string IdOf(VoiceTake take, VoiceSettings settings, string text)
    {
        // The 100 was the pace of the server. It keeps the lines that older versions spoke at the normal pace.
        string voice = settings.Language == VoiceSettings.AnyLanguage ? take.Id : $"{take.Id}\n100\n{settings.Language}";
        string style = settings.CopiesStyle ? "" : "\nvoice only";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{voice}{style}\n{text}")))[..32];
    }
}
