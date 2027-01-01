using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Audiobooks;
using AudioBookGenerator.ViewModels.Books;
using AudioBookGenerator.ViewModels.Characters;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The voice samples of a character, and the audio of a chapter.</summary>
public sealed class VoicesTests : IAsyncLifetime
{
    private const string Project = "The Lanterns";

    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly MainViewModel _main;

    public VoicesTests() => _main = new MainViewModel(_services, _dialogs) { Settings = { ModelName = "qwen" } };

    private CharacterViewModel Profile => Assert.IsType<CharacterViewModel>(_main.Characters.Selected);

    private Character Saved => _services.Projects.GetCharacters(Project).Single(c => c.Name == "Malin");

    public async ValueTask InitializeAsync()
    {
        _services.Projects.CreateProject(Project);
        await _services.Projects.AddBookAsync(Project, "Stone Lantern", SampleBook.Chapters, CancellationToken.None);
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Malin", (CharacterField.VoiceDescription, "A low voice.")));
        await _main.StartCommand.ExecuteAsync(null);
    }

    public ValueTask DisposeAsync()
    {
        _services.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task MakeAsync(string description)
    {
        Profile.VoiceText.Text = description;
        await Profile.Voice.MakeCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task A_new_sample_comes_from_the_changed_description_and_plays_at_once()
    {
        Profile.Voice.SampleText = "Say this.";

        await MakeAsync("A high voice.");

        Assert.Equal(("Say this.", "A high voice."), Assert.Single(_services.Speech.Designed));
        TakeViewModel sample = Assert.Single(Profile.Voice.Samples);
        Assert.True(sample.IsUsed);
        Assert.Equal($"Malin/{sample.Id}.wav", _services.Player.Playing);
        Assert.Equal(sample.Id, Assert.Single(Saved.Voices).Id);
        Assert.Null(Profile.Voice.Status);
        Assert.Null(Profile.Voice.Hint);
    }

    private Task ImportAsync(string? file, string? words)
    {
        _dialogs.PickedFile = file;
        _dialogs.Import = words is null ? null : i => i.Words = words;
        return Profile.Voice.ImportCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task An_imported_file_is_a_sample_that_is_used_and_plays_at_once()
    {
        await MakeAsync("One.");

        await ImportAsync("My voice.mp3", "I am here.");

        Assert.Equal(["Imported from My voice.mp3", "One."], Profile.Voice.Samples.Select(s => s.Description));
        Assert.Equal([true, false], Profile.Voice.Samples.Select(s => s.IsUsed));
        VoiceTake take = Saved.Voices[1];
        Assert.Equal(("I am here.", null), (take.Text, take.Seed));
        Assert.Equal($"Malin/{take.Id}.wav", _services.Player.Playing);
        Assert.Single(_services.Speech.Designed);
        Assert.Equal((false, null), (Profile.Voice.IsBusy, Profile.Voice.Error));
    }

    [Theory]
    [InlineData(null, "Words.", 0)]
    [InlineData("voice.mp3", null, 1)]
    public async Task A_cancel_of_the_import_adds_no_sample(string? file, string? words, int reads)
    {
        await ImportAsync(file, words);

        Assert.Equal(reads, _services.Recordings.Paths.Count);
        Assert.Empty(Saved.Voices);
        Assert.Empty(_services.Audio.Takes);
        Assert.Equal((false, null), (Profile.Voice.IsBusy, Profile.Voice.Error));
    }

    [Fact]
    public async Task A_file_that_cannot_be_read_says_why_and_opens_no_dialog()
    {
        _services.Recordings.Error = new DataException("No sound.", innerException: null);

        await ImportAsync("voice.mp3", "Words.");

        Assert.Equal("No sound.", Profile.Voice.Error);
        Assert.Empty(_dialogs.Imports);
        Assert.Empty(Saved.Voices);
        Assert.False(Profile.Voice.IsBusy);
    }

    /// <summary>8 seconds: the level of each second is its number.</summary>
    private static byte[] Steps() => new Wave(1000, [.. Enumerable.Range(0, 8000).Select(i => (short)((1 + (i / 1000)) * 1000))]).ToFile();

    [Fact]
    public async Task The_user_hears_and_imports_only_the_marked_part()
    {
        _services.Recordings.Sound = Steps();
        Wave? heard = null;
        _dialogs.PickedFile = "voice.mp3";
        _dialogs.Import = i =>
        {
            i.StartText = "2";
            i.EndText = "0:06,0";
            i.PlayCommand.Execute(null);
            Assert.Equal("Malin/import.wav", _services.Player.Playing);
            heard = Wave.Read(_services.Audio.Takes["import"]);
        };

        await Profile.Voice.ImportCommand.ExecuteAsync(null);

        Assert.Equal<(double?, short?, short?)>((4, 3000, 6000), (heard?.Length.TotalSeconds, heard?.Samples[0], heard?.Samples[^1]));
        string id = Assert.Single(Saved.Voices).Id;
        Assert.Equal([id], _services.Audio.Takes.Keys);
        Assert.Equal(4, Wave.Read(_services.Audio.Takes[id]).Length.TotalSeconds, 0.01);
        Assert.Equal($"Malin/{id}.wav", _services.Player.Playing);
    }

    [Theory]
    [InlineData("", "0:02.0")]
    [InlineData("abc", "0:02.0")]
    [InlineData("NaN", "0:02.0")]
    [InlineData("-3", "0:02.0")]
    [InlineData("1:2:3", "0:02.0")]
    [InlineData("0:03.26", "0:03.3")]
    [InlineData(" 4,5 ", "0:04.5")]
    [InlineData("9:99", "0:05.0")]
    public async Task A_typed_start_that_is_no_time_changes_nothing(string typed, string shown)
    {
        _services.Recordings.Sound = Steps();
        await ImportAsync("voice.mp3", words: null);
        SampleImportViewModel import = Assert.Single(_dialogs.Imports);
        import.Start = 2;

        import.StartText = typed;

        Assert.Equal((shown, "0:08.0"), (import.StartText, import.EndText));
    }

    [Fact]
    public async Task A_marked_part_that_is_silent_keeps_the_dialog_open()
    {
        short[] silence = new short[10_000];
        _services.Recordings.Sound = new Wave(1000, [.. Enumerable.Repeat((short)3000, 5000), .. silence]).ToFile();
        await ImportAsync("voice.mp3", words: null);
        SampleImportViewModel import = Assert.Single(_dialogs.Imports);
        bool isClosed = false;
        import.RequestClose += (_, _) => isClosed = true;
        import.Start = 8;

        await import.ConfirmCommand.ExecuteAsync(null);
        Assert.False(isClosed);
        Assert.Contains("too short", import.Error, StringComparison.Ordinal);

        import.Start = 0;
        await import.ConfirmCommand.ExecuteAsync(null);
        Assert.True(isClosed);
        Assert.Null(import.Error);
    }

    [Fact]
    public async Task An_imported_sample_without_words_cannot_copy_the_style()
    {
        await ImportAsync("voice.mp3", "");
        VoiceSettingsViewModel settings = Profile.Voice.Settings;

        Profile.Voice.CustomizeCommand.Execute(Assert.Single(Saved.Voices).Id);
        settings.ResetCommand.Execute(null);
        Assert.Equal((false, false), (settings.CanCopyStyle, settings.CopiesStyle));
        await Profile.Voice.RehearseCommand.ExecuteAsync(null);

        Assert.False(Assert.Single(_services.Speech.Settings).CopiesStyle);
        await ImportAsync("voice.mp3", "Words.");
        Profile.Voice.CustomizeCommand.Execute(Saved.Voices[1].Id);
        Assert.Equal((true, true), (settings.CanCopyStyle, settings.CopiesStyle));
    }

    [Fact]
    public async Task The_user_picks_and_deletes_samples()
    {
        await MakeAsync("One.");
        await MakeAsync("Two.");
        Assert.Equal(["Two.", "One."], Profile.Voice.Samples.Select(s => s.Description));

        Profile.Voice.UseCommand.Execute(Profile.Voice.Samples[1].Id);
        Assert.Equal([false, true], Profile.Voice.Samples.Select(s => s.IsUsed));
        Profile.Voice.DeleteCommand.Execute(Profile.Voice.Samples[1].Id);

        Assert.True(Assert.Single(Profile.Voice.Samples).IsUsed);
        Assert.Single(_services.Audio.Takes);
        Assert.Null(_services.Player.Playing);
    }

    [Fact]
    public async Task The_unused_samples_go_after_a_question_and_the_used_one_stays()
    {
        await MakeAsync("One.");
        Assert.False(Profile.Voice.HasUnused);
        await MakeAsync("Two.");
        await MakeAsync("Three.");
        Profile.Voice.UseCommand.Execute(Profile.Voice.Samples[1].Id);
        _dialogs.Confirm = false;
        await Profile.Voice.DeleteUnusedCommand.ExecuteAsync(null);
        Assert.Equal(3, Saved.Voices.Count);

        _dialogs.Confirm = true;
        await Profile.Voice.DeleteUnusedCommand.ExecuteAsync(null);

        VoiceTake left = Assert.Single(Saved.Voices);
        Assert.Equal(("Two.", true), (left.Description, left.IsUsed));
        Assert.Single(_services.Audio.Takes);
        Assert.False(Profile.Voice.HasUnused);
    }

    private void Move(string quality, int level) => Profile.Voice.Guide.Facets.Single(f => f.Name == quality).Level = level;

    [Fact]
    public async Task The_guide_writes_the_description_of_the_next_sample()
    {
        Profile.VoiceText.Text = "";
        Profile.Voice.Guide.Gender = "Female";
        Profile.Voice.Guide.Age = "29";
        Move("Nasality", 4);

        await Profile.Voice.MakeCommand.ExecuteAsync(null);

        const string Expected = "A female voice, 29 years old. The voice is very nasal.";
        Assert.Equal(Expected, Assert.Single(_services.Speech.Designed).Description);
        Assert.Equal(Expected, Profile.VoiceText.Text);
        Assert.Equal((29, 4), (Saved.Voice?.Age, Saved.Voice?.Levels[VoiceQuality.Nasality]));
        Assert.False(Profile.Voice.HasOwnText);
    }

    [Fact]
    public void The_guide_replaces_the_text_of_the_user_only_after_a_click()
    {
        Move("Pitch", 0);
        Assert.True(Profile.Voice.HasOwnText);
        Assert.Equal("A low voice.", Saved.Get(CharacterField.VoiceDescription));

        Profile.Voice.UseGuideCommand.Execute(null);
        Assert.False(Profile.Voice.HasOwnText);
        Assert.Equal("The voice is very low-pitched.", Saved.Get(CharacterField.VoiceDescription));

        Move("Pitch", 4);
        Assert.Equal("The voice is very high-pitched.", Saved.Get(CharacterField.VoiceDescription));
        Profile.VoiceText.Text = "My own words.";
        Assert.True(Profile.Voice.HasOwnText);
        Profile.Voice.Guide.ClearCommand.Execute(null);
        Assert.Equal("My own words.", Saved.Get(CharacterField.VoiceDescription));
        Assert.Equal("", Profile.Voice.GuideText);
    }

    [Fact]
    public async Task A_persona_starts_with_the_parts_of_its_character_and_gets_its_own()
    {
        Profile.VoiceText.Text = "";
        Profile.Voice.Guide.Gender = "Female";
        _dialogs.Texts.Enqueue("Ghost");
        await Profile.AddPersonaCommand.ExecuteAsync(null);
        Profile.SelectedPersona = Profile.Personas[0];
        Assert.Equal("Female", Profile.Voice.Guide.Gender);

        Move("Volume", 0);

        Assert.Equal("A female voice. It speaks in a whisper.", Saved.Personas[0].Fields[CharacterField.VoiceDescription]);
        Assert.Equal("A female voice.", Saved.Get(CharacterField.VoiceDescription));
        Profile.SelectedPersona = null;
        Assert.Equal(2, Profile.Voice.Guide.Facets.Single(f => f.Name == "Volume").Level);
    }

    [Fact]
    public async Task The_page_opens_with_the_guide_after_the_model_described_the_voice()
    {
        Assert.False(Profile.Voice.IsGuided);
        Character written = SampleBook.Character("Malin", (CharacterField.VoiceDescription, "A male voice."));
        _services.Projects.SaveCharacter(Project, written with { Voice = new VoiceTraits { Gender = VoiceGender.Male } });

        await _main.RefreshCommand.ExecuteAsync(null);

        Assert.True(Profile.Voice.IsGuided);
        Assert.Equal("Male", Profile.Voice.Guide.Gender);
        Assert.False(Saved.IsEdited);
    }

    private VoiceDialViewModel Dial(string label) => Profile.Voice.Settings.Dials.Single(d => d.Label == label);

    /// <summary>Makes a sample, and opens its settings.</summary>
    private async Task CustomizeAsync(string description)
    {
        await MakeAsync(description);
        Profile.Voice.CustomizeCommand.Execute(Profile.Voice.Samples[0].Id);
    }

    [Fact]
    public async Task The_settings_are_a_draft_that_changes_no_sample()
    {
        VoiceSettingsViewModel settings = Profile.Voice.Settings;
        Dial("Pace").Value = 85;
        Assert.Equal((false, 100), (settings.IsOpen, Dial("Pace").Value));

        await CustomizeAsync("One.");
        Dial("Pace").Value = 85;
        settings.Language = "English";
        settings.Language = null;
        settings.CopiesStyle = false;
        Assert.Equal((true, "Sample 1", "85%", "English"), (settings.IsOpen, settings.Title, Dial("Pace").ValueText, settings.Language));
        Assert.Null(Assert.Single(Saved.Voices).Settings);

        settings.ResetCommand.Execute(null);
        Assert.Equal((100, "Auto", true), (Dial("Pace").Value, settings.Language, settings.CopiesStyle));

        Profile.Voice.CustomizeCommand.Execute(Saved.Voices[0].Id);
        Assert.False(settings.IsOpen);
    }

    [Fact]
    public async Task Settings_that_the_user_heard_become_a_new_sample_with_that_sound()
    {
        await CustomizeAsync("One.");
        VoiceTake first = Assert.Single(Saved.Voices);
        Dial("Pace").Value = 85;
        Assert.False(Profile.Voice.KeepCommand.CanExecute(null));
        await Profile.Voice.RehearseCommand.ExecuteAsync(null);
        Dial("Pace").Value = 90;
        Assert.False(Profile.Voice.KeepCommand.CanExecute(null));
        Dial("Pace").Value = 85;
        Assert.True(Profile.Voice.KeepCommand.CanExecute(null));

        byte[] heard = _services.Audio.Takes["rehearsal"];
        Profile.Voice.KeepCommand.Execute(null);

        VoiceTake kept = Saved.Voices[1];
        Assert.Equal([first with { IsUsed = false }, kept], Saved.Voices);
        Assert.Equal(first with { Id = kept.Id, Settings = new VoiceSettings { Pace = 85 }, HasPreview = true }, kept);
        Assert.Equal(_services.Audio.Takes[first.Id], _services.Audio.Takes[kept.Id]);
        Assert.False(Profile.Voice.Settings.IsOpen);
        Assert.Equal(["Pace 85%. One.", "One."], Profile.Voice.Samples.Select(s => s.Description));

        Profile.Voice.PlayCommand.Execute(kept.Id);
        Assert.Equal($"Malin/{kept.Id}-preview.wav", _services.Player.Playing);
        Assert.Equal(heard, _services.Audio.Takes[$"{kept.Id}-preview"]);

        Profile.Voice.DeleteCommand.Execute(kept.Id);
        Assert.Equal(new HashSet<string> { first.Id, "rehearsal" }, [.. _services.Audio.Takes.Keys]);
    }

    [Fact]
    public async Task A_rehearsal_stops_when_its_settings_close()
    {
        await CustomizeAsync("One.");
        _services.Speech.Gate = new TaskCompletionSource().Task;
        Task rehearsal = Profile.Voice.RehearseCommand.ExecuteAsync(null);
        Assert.True(Profile.Voice.IsBusy);

        Profile.Voice.Settings.CloseCommand.Execute(null);
        await rehearsal;

        Assert.False(Profile.Voice.IsBusy);
        Assert.Null(Profile.Voice.Error);
        Assert.DoesNotContain("rehearsal", _services.Audio.Takes.Keys);
    }

    [Fact]
    public async Task A_rehearsal_uses_the_rephrases_of_the_project()
    {
        _services.Projects.SaveRephrases(Project, [new Rephrase("Tynes", "Tines")]);
        await CustomizeAsync("One.");
        Profile.Voice.SampleText = "I am Walter Tynes.";

        await Profile.Voice.RehearseCommand.ExecuteAsync(null);

        Assert.Equal("I am Walter Tines.", Assert.Single(_services.Speech.Spoken).Text);
        Assert.Equal("I am Walter Tynes.", Profile.Voice.SampleText);
    }

    [Fact]
    public async Task The_sound_of_another_sample_is_not_kept()
    {
        await CustomizeAsync("One.");
        await Profile.Voice.RehearseCommand.ExecuteAsync(null);
        Assert.True(Profile.Voice.KeepCommand.CanExecute(null));

        await CustomizeAsync("Two.");

        Assert.Equal("Sample 2", Profile.Voice.Settings.Title);
        Assert.False(Profile.Voice.KeepCommand.CanExecute(null));
    }

    [Fact]
    public async Task The_settings_close_with_their_sample_and_follow_its_number()
    {
        await MakeAsync("One.");
        await CustomizeAsync("Two.");

        Profile.Voice.DeleteCommand.Execute(Saved.Voices[0].Id);
        Assert.Equal((true, "Sample 1"), (Profile.Voice.Settings.IsOpen, Profile.Voice.Settings.Title));

        Profile.Voice.DeleteCommand.Execute(Saved.Voices[0].Id);
        Assert.False(Profile.Voice.Settings.IsOpen);
    }

    [Fact]
    public async Task A_customized_voice_goes_to_another_character_with_its_sound()
    {
        await CustomizeAsync("One.");
        Dial("Volume").Value = 120;
        await Profile.Voice.RehearseCommand.ExecuteAsync(null);
        Profile.Voice.KeepCommand.Execute(null);
        VoiceTake kept = Saved.Voices[1];
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Joel"));
        await _main.RefreshCommand.ExecuteAsync(null);
        _main.Characters.Selected = _main.Characters.Rows.Single(r => r.Name == "Joel");

        Profile.Voice.IsFromOther = true;
        Profile.Voice.Others[1].UseCommand.Execute(null);

        VoiceTake copy = Assert.Single(_services.Projects.GetCharacters(Project).Single(c => c.Name == "Joel").Voices);
        Assert.Equal(kept with { Id = copy.Id }, copy);
        Assert.Equal(_services.Audio.Takes[$"{kept.Id}-preview"], _services.Audio.Takes[$"{copy.Id}-preview"]);
    }

    [Fact]
    public async Task A_rehearsal_says_the_words_with_the_settings_and_adds_no_sample()
    {
        await Profile.Voice.MakeCommand.ExecuteAsync(null);
        Profile.Voice.CustomizeCommand.Execute(Assert.Single(Saved.Voices).Id);
        Dial("Pace").Value = 85;
        Profile.Voice.SampleText = "Say this.";

        await Profile.Voice.RehearseCommand.ExecuteAsync(null);

        Assert.Null(Profile.Voice.Error);
        Assert.Equal("Say this.", Assert.Single(_services.Speech.Spoken).Text);
        double spoken = Wave.Read(FakeSpeechModel.Say("Say this.")).Length.TotalSeconds;
        double pause = new VoiceSettings().PauseInLine / 1000.0;
        Assert.Equal((spoken / 0.85) + pause, Wave.Read(_services.Audio.Takes["rehearsal"]).Length.TotalSeconds, 0.01);
        Assert.Equal("Malin/rehearsal.wav", _services.Player.Playing);
        Assert.Single(Saved.Voices);
        Assert.False(Saved.IsEdited);
        Assert.False(Profile.Voice.IsBusy);
    }

    [Fact]
    public async Task A_persona_has_its_own_samples()
    {
        await MakeAsync("One.");
        _dialogs.Texts.Enqueue("Herald");
        await Profile.AddPersonaCommand.ExecuteAsync(null);
        Assert.Empty(Profile.Voice.Samples);
        Assert.Contains("voice of Malin", Profile.Voice.Hint, StringComparison.Ordinal);

        await MakeAsync("Cold.");

        Assert.Equal("Cold.", Assert.Single(Profile.Voice.Samples).Description);
        Assert.Equal([null, "Herald"], Saved.Voices.Select(v => v.Persona));
    }

    [Fact]
    public async Task The_tree_shows_at_once_which_nodes_have_a_sample_of_their_own()
    {
        _dialogs.Texts.Enqueue("Herald");
        await Profile.AddPersonaCommand.ExecuteAsync(null);
        PersonaViewModel persona = Assert.Single(Profile.Personas);
        List<string> changes = [];
        Profile.PropertyChanged += (_, e) => changes.Add($"character {e.PropertyName}");
        persona.PropertyChanged += (_, e) => changes.Add($"persona {e.PropertyName}");

        await MakeAsync("Cold.");
        Assert.Equal((false, true), (Profile.HasSample, persona.HasSample));
        Assert.Contains("persona HasSample", changes);

        Profile.SelectedPersona = null;
        await MakeAsync("Warm.");
        Assert.Equal((true, true), (Profile.HasSample, persona.HasSample));
        Assert.Contains("character HasSample", changes);

        _dialogs.Texts.Enqueue("Ghost");
        await persona.RenameCommand.ExecuteAsync(null);
        Assert.True(persona.HasSample);

        Profile.Voice.DeleteCommand.Execute(Assert.Single(Profile.Voice.Samples).Id);
        Assert.Equal((false, true), (Profile.HasSample, persona.HasSample));
    }

    [Fact]
    public async Task A_sample_from_a_run_marks_the_persona_in_the_tree()
    {
        _dialogs.Texts.Enqueue("Herald");
        await Profile.AddPersonaCommand.ExecuteAsync(null);
        Profile.VoiceText.Text = "Cold.";
        PersonaViewModel persona = Assert.Single(Profile.Personas);
        Profile.TogglePersona("Herald", SampleBook.Chapter("Chapter 1"));
        _main.Audio.Narration.ListCommand.Execute(null);
        _main.Audio.Narration.Choices.Single(c => c.Title == "Malin").ChooseCommand.Execute(null);
        Assert.False(persona.HasSample);
        bool isTold = false;
        persona.PropertyChanged += (_, e) => isTold |= e.PropertyName == nameof(PersonaViewModel.HasSample);
        _services.Model.Answer = _ => """{"speakers":[]}""";

        await _main.Audio.MakeAudioCommand.ExecuteAsync(null);

        Assert.Null(_main.Audio.Run.Error);
        Assert.True(persona.HasSample);
        Assert.True(isTold);
    }

    [Fact]
    public async Task Each_sample_has_a_new_seed_and_keeps_it()
    {
        for (int i = 0; i < 4; i++)
        {
            await MakeAsync("One.");
        }

        Assert.Equal(4, _services.Speech.Seeds.Distinct().Count());
        Assert.Equal(_services.Speech.Seeds, Saved.Voices.Select(v => v.Seed ?? -1));
        Assert.Equal("", Profile.Voice.Seed);
    }

    [Fact]
    public async Task The_seed_of_a_sample_makes_the_next_ones_until_the_box_is_empty()
    {
        await MakeAsync("One.");
        int? first = Profile.Voice.Samples[0].Seed;

        Profile.Voice.UseSeedCommand.Execute(first);
        await MakeAsync("One, but older.");
        await MakeAsync("One, but colder.");
        Assert.All(Profile.Voice.Samples, s => Assert.Equal(first, s.Seed));

        Profile.Voice.Seed = null;
        await MakeAsync("One.");
        Assert.NotEqual(first, Profile.Voice.Samples[0].Seed);
    }

    [Theory]
    [InlineData(" 42 ", "42")]
    [InlineData("0", "0")]
    [InlineData("2147483647", "2147483647")]
    [InlineData("2147483648", "")]
    [InlineData("-1", "")]
    [InlineData("1.5", "")]
    [InlineData("1,000", "")]
    [InlineData("abc", "")]
    [InlineData("", "")]
    public void Only_a_whole_number_is_a_seed(string typed, string shown)
    {
        Profile.Voice.Seed = "7";
        Profile.Voice.Seed = typed;

        Assert.Equal(shown, Profile.Voice.Seed);
    }

    private async Task<OtherVoiceViewModel> OpenJoelAsync()
    {
        await MakeAsync("One.");
        await MakeAsync("Two.");
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Joel"));
        await _main.RefreshCommand.ExecuteAsync(null);
        _main.Characters.Selected = _main.Characters.Rows.Single(r => r.Name == "Joel");
        Assert.Empty(Profile.Voice.Others);
        Profile.Voice.IsFromOther = true;
        Assert.Equal(["Malin, sample 1", "Malin, sample 2"], Profile.Voice.Others.Select(o => o.Title));
        return Profile.Voice.Others[0];
    }

    [Fact]
    public async Task Another_character_uses_the_same_recording_and_keeps_it()
    {
        OtherVoiceViewModel other = await OpenJoelAsync();
        VoiceTake first = Saved.Voices[0];
        other.PlayCommand.Execute(null);
        Assert.Equal($"Malin/{first.Id}.wav", _services.Player.Playing);

        other.UseCommand.Execute(null);

        Character joel = _services.Projects.GetCharacters(Project).Single(c => c.Name == "Joel");
        VoiceTake copy = Assert.Single(joel.Voices);
        Assert.Equal(first with { Id = copy.Id, IsUsed = true }, copy);
        Assert.NotEqual(first.Id, copy.Id);
        Assert.Equal(_services.Audio.Takes[first.Id], _services.Audio.Takes[copy.Id]);
        Assert.True(Assert.Single(Profile.Voice.Samples).IsUsed);
        Assert.False(joel.IsEdited);
        Assert.Equal(2, Saved.Voices.Count);
        Assert.Equal(2, _services.Speech.Designed.Count);
    }

    [Fact]
    public async Task A_persona_uses_the_voice_of_its_character_and_the_other_way_round()
    {
        await MakeAsync("One.");
        _dialogs.Texts.Enqueue("Herald");
        await Profile.AddPersonaCommand.ExecuteAsync(null);
        await MakeAsync("Cold.");

        Profile.Voice.IsFromOther = true;
        Assert.Single(Profile.Voice.Others).UseCommand.Execute(null);
        Assert.Equal([("One.", true), ("Cold.", false)], Profile.Voice.Samples.Select(s => (s.Description, s.IsUsed)));

        Profile.SelectedPersona = null;
        Profile.Voice.IsFromOther = true;
        Assert.Equal(["Malin (Herald), sample 1", "Malin (Herald), sample 2"], Profile.Voice.Others.Select(o => o.Title));
        Profile.Voice.Others[0].UseCommand.Execute(null);
        Assert.Equal(["Cold.", "One."], Profile.Voice.Samples.Select(s => s.Description));
    }

    [Fact]
    public async Task The_list_of_other_voices_follows_a_change_of_another_character()
    {
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Joel"));
        await _main.RefreshCommand.ExecuteAsync(null);
        CharacterViewModel joel = _main.Characters.Rows.Single(r => r.Name == "Joel");
        joel.Voice.IsFromOther = true;
        Assert.Empty(joel.Voice.Others);
        _main.Characters.Selected = _main.Characters.Rows.Single(r => r.Name == "Malin");
        await MakeAsync("One.");

        _main.Characters.Selected = joel;

        Assert.Equal("Malin, sample 1", Assert.Single(joel.Voice.Others).Title);
        joel.Voice.IsWritten = true;
        Assert.Empty(joel.Voice.Others);
    }

    [Fact]
    public void Only_a_chosen_option_changes_where_the_voice_comes_from()
    {
        VoiceViewModel voice = Profile.Voice;
        Assert.Equal((VoiceSource.Text, true), (voice.Source, voice.IsDescribed));

        voice.IsFromFile = true;
        voice.IsWritten = false;
        voice.IsGuided = false;

        Assert.Equal((VoiceSource.File, false), (voice.Source, voice.IsDescribed));
        Assert.Empty(Saved.Voices);
        Assert.False(Saved.IsEdited);
    }

    [Fact]
    public void A_description_from_the_model_does_not_close_the_import()
    {
        Profile.Voice.IsFromFile = true;
        Character written = Saved with { Fields = new Dictionary<CharacterField, string> { [CharacterField.VoiceDescription] = "A male voice." } };
        _services.Projects.SaveCharacter(Project, written with { Voice = new VoiceTraits { Gender = VoiceGender.Male } });

        _main.Characters.Reload();

        Assert.Equal("Male", Profile.Voice.Guide.Gender);
        Assert.True(Profile.Voice.IsFromFile);

        Profile.Voice.UseSeedCommand.Execute(42);

        Assert.Equal((VoiceSource.Guide, "42"), (Profile.Voice.Source, Profile.Voice.Seed));
    }

    [Fact]
    public async Task A_recording_that_is_gone_gives_a_message_and_no_sample()
    {
        OtherVoiceViewModel other = await OpenJoelAsync();
        _services.Audio.Takes.Clear();

        other.UseCommand.Execute(null);

        Assert.Contains("could not be read", Profile.Voice.Error, StringComparison.Ordinal);
        Assert.Empty(Profile.Voice.Samples);
    }

    [Fact]
    public async Task A_sample_does_not_count_as_a_change_of_the_profile()
    {
        await Profile.Voice.MakeCommand.ExecuteAsync(null);

        Assert.False(Saved.IsEdited);
    }

    [Fact]
    public async Task An_empty_text_gives_the_standard_words_back()
    {
        Profile.Voice.SampleText = "x";
        Profile.Voice.SampleText = " ";
        await Profile.Voice.MakeCommand.ExecuteAsync(null);

        Assert.Contains("Malin", Assert.Single(_services.Speech.Designed).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task While_a_sample_is_made_no_other_job_uses_the_server()
    {
        var gate = new TaskCompletionSource();
        _services.Speech.Gate = gate.Task;
        Task making = Profile.Voice.MakeCommand.ExecuteAsync(null);
        Assert.False(Profile.Voice.MakeCommand.CanExecute(null));

        await _main.Audio.MakeAudioCommand.ExecuteAsync(null);
        await _main.Settings.StopSpeechServersCommand.ExecuteAsync(null);

        Assert.Contains("busy", _main.Run.Error, StringComparison.Ordinal);
        Assert.Contains("busy", _main.Settings.SpeechMessage, StringComparison.Ordinal);
        gate.SetResult();
        await making;
        Assert.Single(Profile.Voice.Samples);
    }

    [Fact]
    public async Task A_cancel_leaves_no_sample_and_no_message()
    {
        _services.Speech.Gate = new TaskCompletionSource().Task;
        Task making = Profile.Voice.MakeCommand.ExecuteAsync(null);

        Profile.Voice.MakeCancelCommand.Execute(null);
        await making;

        Assert.Empty(Profile.Voice.Samples);
        Assert.Null(Profile.Voice.Error);
        Assert.False(Profile.Voice.IsBusy);
    }

    [Fact]
    public async Task The_checked_chapter_gets_its_audio_and_the_new_voices_are_on_the_character_page()
    {
        AudioViewModel page = _main.Audio;
        _services.Model.Answer = _ => """{"speakers":[]}""";

        await page.MakeAudioCommand.ExecuteAsync(null);

        Assert.Null(page.Run.Error);
        Assert.Contains("New voices: Narrator", page.Run.Status, StringComparison.Ordinal);
        Assert.Contains(_main.Characters.Rows, r => r.Name == "Narrator");
        IReadOnlyList<ChapterViewModel> chapters = page.Tree.Books[0].Chapters;
        Assert.Equal([true, false], chapters.Select(c => c.HasAudio));
        Assert.Equal([false, true], chapters.Select(c => c.IsChecked));
        page.PlayAudioCommand.Execute(chapters[1]);
        page.PlayAudioCommand.Execute(chapters[0]);
        Assert.Equal(["Stone Lantern/Chapter 1.wav"], _dialogs.Files);
    }

    [Fact]
    public async Task The_chapters_of_two_books_get_their_audio_in_one_run()
    {
        await _services.Projects.AddBookAsync("The Lanterns", "Salt Lantern", SampleBook.Chapters, TestContext.Current.CancellationToken);
        await _main.RefreshCommand.ExecuteAsync(null);
        AudioViewModel page = _main.Audio;
        _services.Model.Answer = _ => """{"speakers":[]}""";
        page.Tree.SetChecks(_ => true);

        await page.MakeAudioCommand.ExecuteAsync(null);

        Assert.Null(page.Run.Error);
        Assert.StartsWith("4 chapters have their audio. New voices: Narrator.", page.Run.Status, StringComparison.Ordinal);
        Assert.All(page.Tree.Chapters, c => Assert.True(c.HasAudio));
    }

    [Fact]
    public async Task The_server_stops_with_the_app()
    {
        Assert.False(_main.MustShutDown);
        await Profile.Voice.MakeCommand.ExecuteAsync(null);
        Assert.True(_main.MustShutDown);

        await _main.ShutDownAsync();

        Assert.False(_main.MustShutDown);
        await _main.Settings.StopSpeechServersCommand.ExecuteAsync(null);
        Assert.Contains("no speech server", _main.Settings.SpeechMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_server_that_the_user_starts_is_not_started_by_the_app()
    {
        _main.Settings.DesignServer.IsManaged = false;
        _main.Settings.DesignServer.Address = " http://other:1 ";

        await Profile.Voice.MakeCommand.ExecuteAsync(null);

        Assert.Contains("http://other:1", Profile.Voice.Error, StringComparison.Ordinal);
        Assert.Empty(_services.Servers.Commands);
    }
}
