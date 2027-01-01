using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Platform;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>From a chapter file, the profiles and the samples to one audio file.</summary>
public sealed class AudiobookTests
{
    private const string Project = "The Lanterns";
    private const string Text = "Chapter 1\n\n\u201cWho are you?\u201d Malin asked. \u201cSpeak.\u201d\n\n\u201cNobody,\u201d said a man.";

    private const string Speakers = """
        {"speakers":[{"quote":2,"speaker":"Malin"},{"quote":4,"speaker":"Malin"},{"quote":5,"speaker":"Other man"},
          {"quote":99,"speaker":"Malin"}]}
        """;

    private static readonly ChapterRef s_chapter = SampleBook.Chapter("Chapter 1");

    private readonly FakeProjectStore _projects = new();
    private readonly FakeAudioStore _audio = new();
    private readonly FakeSpeechModel _speech = new();
    private readonly FakeLanguageModel _model = new() { Answer = _ => Speakers };
    private readonly FakePrograms _programs = new();
    private readonly FakeServerManager _servers;
    private readonly SpeechHost _host;
    private readonly List<AudiobookProgress> _reports = [];
    private AudioFormat _format = AudioFormat.Mp3;

    public AudiobookTests()
    {
        _servers = new FakeServerManager(_speech);
        _host = new SpeechHost(_speech, _model, _servers, TimeProvider.System);
        _projects.CreateProject(Project);
        _projects.SaveCharacter(Project, SampleBook.Character("Malin", (CharacterField.VoiceDescription, "A female voice.")));
    }

    private Character Malin => _projects.GetCharacters(Project).Single(c => c.Name == "Malin");

    private Task<AudiobookResult> RunAsync(string text) => RunAsync(text, new SpeechServer());

    private Task<AudiobookResult> RunAsync(string text, SpeechServer speech) =>
        RunAsync(text, new SpeechServers(speech, speech), new ModelServer("ollama", "a", "m"));

    private Task<AudiobookResult> RunAsync(string text, SpeechServers speech, ModelServer server)
    {
        var data = new DataClients(_projects, _audio, new FakeBookReader(), new FakeRecordingReader(), _model, _speech, _servers);
        var maker = new AudiobookMaker(data, _host, _programs);
        ChapterText[] chapters = [new("Chapter 1", text)];
        var request = new AudiobookRequest(Project, new Book("Stone Lantern"), chapters, server, speech, _format);

        return maker.RunAsync(request, _reports.Add, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Each_line_has_the_voice_of_its_speaker()
    {
        AudiobookResult result = await RunAsync(Text);

        Assert.Equal(["Stone Lantern/Chapter 1.mp3"], result.Files);
        Assert.Equal(["Narrator", "Malin", "Other man"], result.NewVoices);
        Assert.Equal(["start Voices", "start Lines"], _servers.Commands);
        var spoken = _speech.Spoken.ToDictionary(s => s.Text, s => s.Voice);
        Assert.Equal(6, spoken.Count);
        Assert.Contains("The old road", spoken["Chapter 1"], StringComparison.Ordinal);
        Assert.Contains("The old road", spoken["Malin asked."], StringComparison.Ordinal);
        Assert.Contains("Malin", spoken["Who are you?"], StringComparison.Ordinal);
        Assert.Contains("Other man", spoken["Nobody,"], StringComparison.Ordinal);
        Assert.Equal(Malin.Voices.Single().Id, _audio.Takes.Keys.Intersect(Malin.Voices.Select(v => v.Id)).Single());
    }

    [Fact]
    public async Task A_text_model_on_the_same_card_takes_turns_with_the_speech_servers()
    {
        var speech = new SpeechServers(new SpeechServer(), new SpeechServer()) { TextModel = "m" };
        ModelServer text = new("ollama", "", "m") { SharesCard = true };
        _model.Unload = _ => _servers.Commands.Add("unload");
        _model.Answer = _ =>
        {
            _servers.Commands.Add("ask");
            return Speakers;
        };

        await RunAsync(Text, speech, text);
        Assert.Equal(["ask", "unload", "start Voices", "unload", "start Lines"], _servers.Commands);
        _servers.Commands.Clear();

        await RunAsync(Text, speech, text);
        Assert.Empty(_servers.Commands);

        await RunAsync(Text + "\n\nThe end.", speech, text);
        Assert.Equal(["stop Lines", "ask", "unload", "start Lines"], _servers.Commands);
    }

    [Fact]
    public async Task A_remote_model_makes_the_voices_and_the_lines_at_the_rate_of_the_local_one()
    {
        await RunAsync(Text, new SpeechServer { Provider = "openrouter", Model = "qwen/qwen-audio-3.1-tts-next" });

        Assert.All(_speech.Endpoints, e => Assert.Equal(("qwen/qwen-audio-3.1-tts-next", true), (e.Model, e.IsRemote)));
        Assert.Empty(_servers.Commands);
        Assert.Equal(Wave.SpeechRate, Wave.Read(_audio.Audio[s_chapter]).Rate);
        Assert.All(_audio.Takes.Values, t => Assert.Equal(Wave.SpeechRate, Wave.Read(t).Rate));
    }

    [Fact]
    public async Task A_second_run_asks_for_nothing_and_a_new_voice_changes_only_its_own_lines()
    {
        await RunAsync(Text);
        int questions = _model.Questions.Count;
        _speech.Spoken.Clear();
        await RunAsync(Text);
        Assert.Empty(_speech.Spoken);

        var take = new VoiceTake("new", Persona: null, "lower", "a text", IsUsed: true);
        _audio.SaveTake(Project, "Malin", take.Id, FakeSpeechModel.Say("a text"));
        _projects.SaveCharacter(Project, Takes.Add(Malin, take));
        await RunAsync(Text);

        Assert.Equal(["Speak.", "Who are you?"], _speech.Spoken.Select(s => s.Text).Order());
        Assert.Equal(questions, _model.Questions.Count);
        Assert.Equal(6, _audio.Lines.Count);
    }

    [Fact]
    public async Task A_new_rephrase_speaks_only_the_lines_with_its_words_again()
    {
        await RunAsync(Text);
        _speech.Spoken.Clear();
        _projects.SaveRephrases(Project, [new Rephrase("Malin", "Maleen"), new Rephrase("chapter", "Part")]);

        await RunAsync(Text);

        Assert.Equal(["Maleen asked.", "Part 1"], _speech.Spoken.Select(s => s.Text).Order());
        Assert.Contains(_audio.GetScript(Project, s_chapter)?.Lines ?? [], l => l.Text == "Malin asked.");
    }

    private static Character With(Character character, VoiceSettings settings) =>
        character with { Voices = [.. character.Voices.Select(v => v with { Settings = settings })] };

    private async Task<TimeSpan> RunWithAsync(VoiceSettings settings)
    {
        _speech.Spoken.Clear();
        _projects.SaveCharacter(Project, With(Malin, settings));
        await RunAsync(Text);
        return Wave.Read(_audio.Audio[s_chapter]).Length;
    }

    [Fact]
    public async Task Another_language_or_style_speaks_only_the_lines_of_that_voice_again()
    {
        await RunAsync(Text);

        await RunWithAsync(new VoiceSettings { Language = "English" });
        Assert.Equal(["Speak.", "Who are you?"], _speech.Spoken.Select(s => s.Text).Order());

        await RunWithAsync(new VoiceSettings { Language = "English", CopiesStyle = false });
        Assert.Equal(["Speak.", "Who are you?"], _speech.Spoken.Select(s => s.Text).Order());
    }

    [Fact]
    public async Task Another_pause_or_volume_only_joins_the_lines_again()
    {
        await RunAsync(Text);
        TimeSpan before = Wave.Read(_audio.Audio[s_chapter]).Length;

        // Malin has one line inside the paragraph, and one at its end.
        TimeSpan after = await RunWithAsync(new VoiceSettings { PauseAfterLine = 1250, PauseAfterParagraph = 2650, Volume = 50 });

        Assert.Empty(_speech.Spoken);
        Assert.Equal(3, (after - before).TotalSeconds, 0.01);
    }

    [Fact]
    public async Task Another_pace_stretches_the_lines_that_are_there()
    {
        await RunAsync(Text);
        TimeSpan before = Wave.Read(_audio.Audio[s_chapter]).Length;

        TimeSpan after = await RunWithAsync(new VoiceSettings { Pace = 80 });

        // Malin says 4 words of 0.4 seconds.
        Assert.Empty(_speech.Spoken);
        Assert.Equal(0.4, (after - before).TotalSeconds, 0.05);
    }

    [Fact]
    public async Task A_line_over_the_longest_piece_has_a_pause_between_its_pieces()
    {
        string sentence = string.Join(' ', Enumerable.Repeat("dark", 18)) + ".";

        await RunAsync($"It was {sentence} It was {sentence}");
        Assert.Equal(2, _speech.Spoken.Count);
        Character narrator = _projects.GetCharacters(Project).Single(c => c.Name == Roles.Narrator);
        _projects.SaveCharacter(Project, With(narrator, new VoiceSettings { LongestPiece = 100 }));
        _speech.Spoken.Clear();
        await RunAsync($"It was {sentence} It was {sentence}");

        Assert.Equal([$"It was {sentence}"], _speech.Spoken.Select(s => s.Text));
    }

    /// <summary>The voice of a line is the text of its sample, so each voice has its own words here.</summary>
    private void SaveWithVoices(Character character, string?[] personas)
    {
        foreach (string? persona in personas)
        {
            string name = persona ?? character.Name;
            _audio.SaveTake(Project, character.Id, name, FakeSpeechModel.Say(name));
            character = Takes.Add(character, new VoiceTake(name, persona, "a voice", name, IsUsed: true));
        }

        _projects.SaveCharacter(Project, character);
    }

    private void Tell(string? characterId, string? persona)
    {
        foreach (Character character in Narrators.Set(_projects.GetCharacters(Project), [s_chapter], characterId, persona))
        {
            _projects.SaveCharacter(Project, character);
        }
    }

    [Fact]
    public async Task An_old_persona_tells_the_chapter_and_the_young_one_speaks_in_it()
    {
        Character malin = Personas.Toggle(Personas.Add(Personas.Add(Malin, "Young"), "Old"), "Young", s_chapter);
        SaveWithVoices(malin, ["Young", "Old"]);
        Tell("Malin", "Old");

        AudiobookResult result = await RunAsync(Text);

        Assert.Equal(["Other man"], result.NewVoices);
        var spoken = _speech.Spoken.ToDictionary(s => s.Text, s => s.Voice);
        Assert.Equal(("Old", "Old", "Young"), (spoken["Chapter 1"], spoken["Malin asked."], spoken["Who are you?"]));
        ModelQuestion question = Assert.Single(_model.Questions);
        Assert.Equal(ModelJob.FindSpeakers, question.Job);
        Assert.Contains("\"I\" and \"me\" are Malin.", question.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Another_persona_as_narrator_changes_only_the_narration_and_asks_nothing()
    {
        SaveWithVoices(Personas.Add(Malin, "Old"), [null, "Old"]);
        Tell("Malin", persona: null);
        await RunAsync(Text);
        int questions = _model.Questions.Count;
        _speech.Spoken.Clear();

        Tell("Malin", "Old");
        await RunAsync(Text);

        Assert.Equal(questions, _model.Questions.Count);
        Assert.Equal(["Chapter 1", "Malin asked.", "said a man."], _speech.Spoken.Select(s => s.Text).Order());
        Assert.All(_speech.Spoken, s => Assert.Equal("Old", s.Voice));
    }

    [Fact]
    public async Task The_standard_narrator_is_nobody_for_the_model()
    {
        await RunAsync(Text);

        Assert.DoesNotContain("tells this chapter", Assert.Single(_model.Questions).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_title_before_speech_only_has_the_voice_of_the_narrator()
    {
        SaveWithVoices(SampleBook.Character("Joel"), [null]);
        Tell("Joel", persona: null);
        _model.Answer = _ => """{"speakers":[{"quote":1,"speaker":"Malin"}]}""";

        AudiobookResult result = await RunAsync("\u201cI am Malin.\u201d");

        Assert.Equal(["Malin"], result.NewVoices);
        Assert.Equal("Joel", _speech.Spoken.Single(s => s.Text == "Chapter 1").Voice);
    }

    [Fact]
    public async Task A_line_that_fails_stops_the_run_and_the_next_run_continues()
    {
        _speech.Refused = "Speak.";
        await Assert.ThrowsAsync<DataException>(() => RunAsync(Text));
        Assert.Empty(_audio.Audio);
        _speech.Refused = null;

        await RunAsync(Text);

        Assert.Single(_audio.Audio);
        Assert.Equal(_speech.Spoken.Count, _speech.Spoken.Distinct().Count());
    }

    [Fact]
    public async Task A_wav_file_needs_no_ffmpeg()
    {
        _format = AudioFormat.Wav;
        _programs.Result = new ProgramResult(ProgramResult.NotFound, "", "no such program");

        AudiobookResult result = await RunAsync(Text);

        Assert.True(result.IsConverted);
        Assert.Equal(["Stone Lantern/Chapter 1.wav"], result.Files);
        Assert.Empty(_programs.Runs);
    }

    [Fact]
    public async Task Without_ffmpeg_another_type_stops_before_the_work_starts()
    {
        _programs.Result = new ProgramResult(ProgramResult.NotFound, "", "no such program");

        DataException error = await Assert.ThrowsAsync<DataException>(() => RunAsync(Text));

        Assert.StartsWith("MP3 files need the program ffmpeg", error.Message, StringComparison.Ordinal);
        Assert.Empty(_model.Questions);
        Assert.Empty(_servers.Commands);
        Assert.Empty(_audio.Audio);
    }

    [Fact]
    public async Task A_type_that_ffmpeg_cannot_make_leaves_the_wav_file()
    {
        _programs.Result = new ProgramResult(1, "", "Unknown encoder");

        AudiobookResult result = await RunAsync(Text);

        Assert.False(result.IsConverted);
        Assert.Equal(["Stone Lantern/Chapter 1.wav"], result.Files);
    }

    [Theory]
    [InlineData(AudioFormat.Mp3, "libmp3lame", "mp3")]
    [InlineData(AudioFormat.M4a, "aac", "m4a")]
    [InlineData(AudioFormat.Flac, "flac", "flac")]
    [InlineData(AudioFormat.Opus, "libopus", "opus")]
    public async Task Each_type_has_its_codec_and_the_names_of_the_chapter(AudioFormat format, string codec, string extension)
    {
        _format = format;

        AudiobookResult result = await RunAsync(Text);

        Assert.Equal([$"Stone Lantern/Chapter 1.{extension}"], result.Files);
        IReadOnlyList<string> arguments = _programs.Runs[^1];
        Assert.Equal(codec, arguments[arguments.ToList().IndexOf("-codec:a") + 1]);
        Assert.Contains("title=Chapter 1", arguments);
        Assert.Contains("album=Stone Lantern", arguments);
        Assert.Equal(result.Files[0], arguments[^1]);
    }

    [Fact]
    public async Task A_file_without_its_heading_gets_the_title_from_the_narrator()
    {
        await RunAsync("It was dark.");

        Assert.Equal(["Chapter 1", "It was dark."], _speech.Spoken.Select(s => s.Text).Order());
        Assert.Empty(_model.Questions);
    }

    [Fact]
    public async Task A_corrected_chapter_and_a_new_character_give_a_new_script()
    {
        await RunAsync(Text);
        await RunAsync(Text + "\n\nThe end.");
        Assert.Equal(2, _model.Questions.Count);

        _projects.SaveCharacter(Project, SampleBook.Character("Nobody"));
        await RunAsync(Text + "\n\nThe end.");

        Assert.Equal(3, _model.Questions.Count);
        Assert.Contains("- Nobody:", _model.Questions[^1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_answer_without_most_of_the_speakers_is_refused_after_a_second_try()
    {
        _model.Answer = _ => """{"speakers":[{"quote":2,"speaker":"Malin"}]}""";

        await Assert.ThrowsAsync<DataException>(() => RunAsync(Text));

        Assert.Equal(2, _model.Questions.Count);
    }

    [Fact]
    public void Two_personas_in_a_chapter_give_the_model_a_choice_and_one_does_not()
    {
        Character malin = Personas.Add(Personas.Add(SampleBook.Character("Malin"), "Scout"), "Herald");
        malin = Personas.Toggle(malin, "Scout", s_chapter);

        Role role = Roles.In(s_chapter, "", Narrator.Standard, [malin])[0];
        Assert.Equal(("Malin", "Scout"), (role.Label, role.Persona));

        malin = Personas.Toggle(malin, "Herald", s_chapter);

        Assert.Equal(["Malin (Scout)", "Malin (Herald)"], Roles.In(s_chapter, "", Narrator.Standard, [malin]).Take(2).Select(r => r.Label));
    }

    [Fact]
    public void Only_characters_of_the_chapter_can_speak()
    {
        Character scout = SampleBook.Character("Malin") with { Aliases = ["the scout"] };

        Character[] characters = [scout, SampleBook.Character("Joel"), SampleBook.Character("Narrator")];

        IReadOnlyList<Role> roles = Roles.In(s_chapter, "He saw the Scout.", Narrator.Standard, characters);
        Assert.Equal(["Malin", "Other man", "Other woman", "Narrator"], roles.Select(r => r.Label));

        roles = Roles.In(s_chapter, "I saw nobody.", new Narrator("Joel", Persona: null), characters);
        Assert.Equal(["Joel", "Other man", "Other woman", "Narrator"], roles.Select(r => r.Label));
    }
}
