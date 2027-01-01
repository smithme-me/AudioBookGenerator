using AudioBookGenerator.Core.Settings;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Platform;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The settings dialog: each change is saved at once.</summary>
public sealed class SettingsTests : IDisposable
{
    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();

    public void Dispose() => _services.Dispose();

    private SettingsViewModel Create() => new(_services, _dialogs);

    [Fact]
    public void The_defaults_follow_the_OS()
    {
        SettingsViewModel settings = Create();

        Assert.Null(settings.PrefersDarkTheme);
        Assert.True(settings.UseSystemAccent);
        Assert.Null(settings.AccentColor);
        Assert.Equal(25, settings.Transparency);
    }

    [Fact]
    public void The_theme_is_saved_and_tells_the_app()
    {
        SettingsViewModel settings = Create();
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.ThemeIndex = (int)AppTheme.Dark;

        Assert.True(settings.PrefersDarkTheme);
        Assert.Contains(nameof(SettingsViewModel.PrefersDarkTheme), changed);
        Assert.Equal(AppTheme.Dark, _services.Settings.Load().Theme);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(40, 40)]
    [InlineData(500, 80)]
    public void The_transparency_stays_between_solid_and_the_limit(int value, int expected)
    {
        SettingsViewModel settings = Create();

        settings.Transparency = value;

        Assert.Equal(expected, settings.Transparency);
    }

    [Fact]
    public void A_transparency_out_of_range_in_the_file_is_limited()
    {
        _services.Settings.Save(new AppSettings { Transparency = 1000 });

        SettingsViewModel settings = Create();

        Assert.Equal(80, settings.Transparency);
    }

    [Fact]
    public void The_audio_files_are_wav_and_another_type_is_saved()
    {
        SettingsViewModel settings = Create();
        Assert.Equal(["WAV", "MP3", "M4A", "FLAC", "OPUS"], settings.Audio.Formats);
        Assert.Equal((0, false, false), (settings.Audio.Index, settings.Audio.CanChange, settings.Audio.IsMissing));

        settings.Tab = SettingsViewModel.AudioTab;
        Assert.Equal((true, false), (settings.Audio.CanChange, settings.Audio.IsMissing));
        settings.Audio.Index = 1;

        Assert.Equal(AudioFormat.Mp3, _services.Settings.Load().AudioFormat);
        Assert.Equal(1, Create().Audio.Index);
    }

    [Fact]
    public void Without_ffmpeg_the_user_can_only_go_back_to_wav()
    {
        _services.Programs.Result = new ProgramResult(ProgramResult.NotFound, "", "no such program");
        _services.Settings.Save(new AppSettings { AudioFormat = AudioFormat.Flac });
        SettingsViewModel settings = Create();

        settings.Tab = SettingsViewModel.AudioTab;
        Assert.Equal((true, true), (settings.Audio.CanChange, settings.Audio.IsMissing));
        settings.Audio.Index = 0;

        Assert.False(settings.Audio.CanChange);
        Assert.Equal(AudioFormat.Wav, _services.Settings.Load().AudioFormat);
    }

    [Fact]
    public void An_unknown_audio_type_is_wav()
    {
        _services.Settings.Save(new AppSettings { AudioFormat = (AudioFormat)99 });

        SettingsViewModel settings = Create();
        Assert.Equal(0, settings.Audio.Index);
        settings.Audio.Index = -1;

        Assert.Equal(0, settings.Audio.Index);
    }

    [Fact]
    public void Turning_the_system_accent_off_takes_the_typed_color()
    {
        SettingsViewModel settings = Create();

        settings.UseSystemAccent = false;

        Assert.Equal(SettingsViewModel.DefaultAccent, settings.AccentColor);
        Assert.Equal(SettingsViewModel.DefaultAccent, _services.Settings.Load().AccentColor);
    }

    [Fact]
    public void A_swatch_sets_the_accent_color()
    {
        SettingsViewModel settings = Create();
        settings.UseSystemAccent = false;

        settings.PickAccentCommand.Execute("#8764b8");

        Assert.Equal("#8764B8", settings.AccentColor);
        Assert.Equal("#8764B8", settings.AccentText);
    }

    [Theory]
    [InlineData("12AB34", "#12AB34")]
    [InlineData(" #c239b3 ", "#C239B3")]
    public void A_typed_color_is_taken_once_it_is_whole(string text, string expected)
    {
        SettingsViewModel settings = Create();
        settings.UseSystemAccent = false;

        settings.AccentText = text;

        Assert.Equal(expected, settings.AccentColor);
        Assert.Null(settings.AccentError);
    }

    [Theory]
    [InlineData("#12")]
    [InlineData("#GGGGGG")]
    [InlineData("#1234567")]
    [InlineData("red")]
    [InlineData("")]
    public void A_text_that_is_not_a_color_keeps_the_old_color_and_says_why(string text)
    {
        SettingsViewModel settings = Create();
        settings.UseSystemAccent = false;

        settings.AccentText = text;

        Assert.Equal(SettingsViewModel.DefaultAccent, settings.AccentColor);
        Assert.NotNull(settings.AccentError);
    }

    [Fact]
    public void A_damaged_accent_color_in_the_file_uses_the_OS_color()
    {
        _services.Settings.Save(new AppSettings { AccentColor = "not a color" });

        SettingsViewModel settings = Create();

        Assert.True(settings.UseSystemAccent);
        Assert.Null(settings.AccentColor);
    }

    [Fact]
    public void Turning_the_system_accent_on_again_removes_the_override()
    {
        SettingsViewModel settings = Create();
        settings.UseSystemAccent = false;

        settings.UseSystemAccent = true;

        Assert.Null(settings.AccentColor);
        Assert.Null(_services.Settings.Load().AccentColor);
    }

    [Fact]
    public void The_log_folder_opens()
    {
        Create().OpenLogsCommand.Execute(null);

        Assert.Equal([_services.Paths.LogsDirectory], _dialogs.Folders);
    }

    [Fact]
    public void Each_job_has_its_own_level_of_thinking_and_the_model_decides_at_first()
    {
        SettingsViewModel settings = Create();
        Assert.Equal(Enum.GetValues<ModelJob>(), settings.Thinking.Select(t => t.Job));
        Assert.Equal(settings.Thinking.Count, settings.Thinking.Select(t => t.Title).Distinct().Count());
        Assert.All(settings.Thinking, t => Assert.Equal((0, Enum.GetValues<ThinkingLevel>().Length), (t.Index, t.Levels.Count)));

        settings.Thinking.Single(t => t.Job == ModelJob.FindSpeakers).Index = 4;

        IReadOnlyDictionary<ModelJob, ThinkingLevel> saved = Create().ModelServer.Thinking;
        Assert.Equal(settings.ModelServer.Thinking, saved);
        Assert.Equal((ThinkingLevel.High, ThinkingLevel.ModelDefault), (saved[ModelJob.FindSpeakers], saved[ModelJob.WriteProfile]));
    }

    [Fact]
    public void An_unknown_level_of_thinking_is_the_default_of_the_model()
    {
        var levels = new Dictionary<ModelJob, ThinkingLevel> { [ModelJob.Test] = (ThinkingLevel)99, [(ModelJob)99] = ThinkingLevel.High };
        _services.Settings.Save(new AppSettings { Thinking = levels });

        ThinkingViewModel row = Create().Thinking.Single(t => t.Job == ModelJob.Test);
        row.Index = -1;

        Assert.Equal(0, row.Index);
    }

    [Fact]
    public async Task Connect_shows_the_models_and_picks_one()
    {
        SettingsViewModel settings = Create();
        settings.ModelAddress = " https://192.0.2.10 ";

        await settings.FindModelsCommand.ExecuteAsync(null);

        Assert.Equal(["gemma", "qwen"], settings.Models);
        Assert.Equal("gemma", settings.ModelName);
        Assert.Equal(("https://192.0.2.10", "gemma"), (_services.Settings.Load().ModelAddress, _services.Settings.Load().ModelName));
    }

    [Fact]
    public void A_new_user_has_the_Ollama_of_this_computer_which_shares_the_graphics_card()
    {
        SettingsViewModel settings = Create();
        settings.ModelName = "qwen3:8b";

        Assert.Equal(("", true, true), (settings.ModelAddress, settings.CanShareCard, settings.SharesCard));
        Assert.Null(settings.AddressHint);
        Assert.Equal((true, "qwen3:8b"), (settings.ModelServer.SharesCard, settings.SpeechServers.TextModel));

        settings.SharesCard = false;

        Assert.Equal((false, null), (settings.ModelServer.SharesCard, settings.SpeechServers.TextModel));
        Assert.False(Create().SharesCard);
    }

    [Fact]
    public void An_address_turns_the_sharing_off_and_tells_why()
    {
        SettingsViewModel settings = Create();
        settings.ModelName = "qwen3:8b";
        List<string?> changes = [];
        settings.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        settings.ModelAddress = "http://localhost:11434";

        Assert.Equal((false, false), (settings.CanShareCard, settings.ModelServer.SharesCard));
        Assert.Contains("leave the address empty", settings.AddressHint, StringComparison.Ordinal);
        Assert.Contains(nameof(settings.CanShareCard), changes);
        Assert.Contains(nameof(settings.AddressHint), changes);

        settings.Provider = new ProviderViewModel("anthropic");

        Assert.Equal((false, null), (settings.CanShareCard, settings.AddressHint));
    }

    [Theory]
    [InlineData("glm-5.2:cloud", true)]
    [InlineData("qwen3:8b", false)]
    public void Nothing_is_shared_for_a_model_or_servers_that_are_elsewhere(string model, bool isManaged)
    {
        SettingsViewModel settings = Create();
        settings.ModelName = model;
        settings.DesignServer.IsManaged = isManaged;
        settings.CloneServer.IsManaged = isManaged;

        Assert.Equal((false, null), (settings.ModelServer.SharesCard, settings.SpeechServers.TextModel));
    }

    [Fact]
    public async Task Connect_keeps_the_model_that_the_user_chose()
    {
        SettingsViewModel settings = Create();
        settings.ModelName = "qwen";

        await settings.FindModelsCommand.ExecuteAsync(null);

        Assert.Equal("qwen", settings.ModelName);
    }

    [Fact]
    public async Task A_model_that_the_server_lists_twice_shows_once()
    {
        _services.Settings.Save(new AppSettings { ModelName = "gemma" });
        SettingsViewModel settings = Create();
        _services.Model.Models.InsertRange(0, ["gemma", "gemma", "qwen"]);

        await settings.ListModelsCommand.ExecuteAsync(null);

        Assert.Equal(["gemma", "qwen"], settings.Models);
        Assert.Equal("gemma", settings.ModelName);
    }

    [Fact]
    public async Task The_settings_open_with_all_models_of_the_server()
    {
        _services.Settings.Save(new AppSettings { ModelName = "qwen" });
        var main = new MainViewModel(_services, _dialogs);

        await main.OpenSettingsCommand.ExecuteAsync(null);

        Assert.Equal(["gemma", "qwen"], main.Settings.Models);
        Assert.Equal("qwen", main.Settings.ModelName);
    }

    [Fact]
    public async Task A_model_that_the_server_lost_stays_until_the_user_chooses_another_one()
    {
        _services.Settings.Save(new AppSettings { ModelName = "old" });
        SettingsViewModel settings = Create();

        await settings.ListModelsCommand.ExecuteAsync(null);

        Assert.Equal(["old", "gemma", "qwen"], settings.Models);
        Assert.Equal(("old", "old"), (settings.ModelName, _services.Settings.Load().ModelName));
        Assert.Contains("does not have old", settings.ModelMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_slow_list_of_the_server_before_is_dropped()
    {
        SettingsViewModel settings = Create();
        var gate = new TaskCompletionSource();
        _services.Model.ModelsGate = gate.Task;
        Task slow = settings.ListModelsCommand.ExecuteAsync(null);
        _services.Model.ModelsGate = Task.CompletedTask;
        _services.Model.Models.Remove("gemma");

        await settings.FindModelsCommand.ExecuteAsync(null);
        gate.SetResult();
        await slow;

        Assert.Equal(["qwen"], settings.Models);
    }

    [Fact]
    public async Task A_server_that_is_off_gives_a_message_and_keeps_the_model()
    {
        SettingsViewModel settings = Create();
        settings.ModelName = "qwen";
        _services.Model.Error = new HttpRequestException("No connection.");

        await settings.FindModelsCommand.ExecuteAsync(null);

        Assert.NotNull(settings.ModelMessage);
        Assert.Equal("qwen", Assert.Single(Create().Models));
    }

    [Fact]
    public async Task Connect_keeps_a_model_that_the_user_typed_and_that_the_server_does_not_have()
    {
        SettingsViewModel settings = Create();
        settings.ModelName = " my-model ";

        await settings.FindModelsCommand.ExecuteAsync(null);

        Assert.Equal("my-model", settings.ModelName);
        Assert.Contains("does not have my-model", settings.ModelMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_providers_show_which_of_them_have_a_key()
    {
        var main = new MainViewModel(_services, _dialogs);

        await main.OpenSettingsCommand.ExecuteAsync(null);

        Assert.Equal(["anthropic", "ollama", "google (no key)"], main.Settings.Providers.Select(p => p.Label));
        Assert.Equal("ollama", main.Settings.Provider.Id);
    }

    [Fact]
    public async Task Each_provider_keeps_its_model()
    {
        SettingsViewModel settings = Create();
        settings.ModelName = "qwen";
        await settings.ListProvidersCommand.ExecuteAsync(null);

        settings.Provider = settings.Providers.Single(p => p.Id == "anthropic");
        Assert.Equal("", settings.ModelName);
        settings.ModelName = "claude";
        Assert.Equal(("anthropic", "claude"), (settings.ModelServer.Provider, settings.ModelServer.Model));
        Assert.Equal("claude", Create().ModelName);
        Assert.Contains("anthropic", settings.ModelHint, StringComparison.Ordinal);

        settings.Provider = settings.Providers.Single(p => p.Id == "ollama");

        Assert.Equal("qwen", settings.ModelName);
        Assert.Equal("claude", _services.Settings.Load().OtherModels?["anthropic"]);
    }

    [Fact]
    public async Task A_provider_without_a_key_works_after_the_user_saves_one()
    {
        SettingsViewModel settings = Create();
        await settings.ListProvidersCommand.ExecuteAsync(null);
        settings.Provider = settings.Providers.Single(p => p.Id == "google");
        Assert.Contains("no key for google", settings.ModelMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("google", _services.Model.Asked);
        Assert.False(settings.Key.SaveCommand.CanExecute(null));

        settings.Key.ToggleCommand.Execute(null);
        Assert.True(settings.Key.IsOpen);
        settings.Key.Text = " a-secret ";
        await settings.Key.SaveCommand.ExecuteAsync(null);

        Assert.Equal([("google", "", "a-secret")], _services.Model.Keys);
        Assert.Null(settings.Key.Text);
        Assert.False(settings.Key.IsOpen);
        Assert.Equal("google", settings.Provider.Label);
        Assert.Equal(["gemma", "qwen"], settings.Models);
    }

    [Fact]
    public async Task A_key_that_cannot_be_saved_stays_in_the_box()
    {
        SettingsViewModel settings = Create();
        await settings.ListProvidersCommand.ExecuteAsync(null);
        settings.Provider = settings.Providers.Single(p => p.Id == "google");
        settings.Key.ToggleCommand.Execute(null);
        settings.Key.Text = "a-secret";
        _services.Model.Error = new DataException("The key store failed.", innerException: null);

        await settings.Key.SaveCommand.ExecuteAsync(null);

        Assert.Equal("The key store failed.", settings.ModelMessage);
        Assert.Equal("a-secret", settings.Key.Text);
        Assert.True(settings.Key.IsOpen);
        Assert.False(settings.Provider.HasKey);
    }

    [Fact]
    public async Task A_key_with_a_name_stays_with_its_provider()
    {
        SettingsViewModel settings = Create();
        await settings.ListProvidersCommand.ExecuteAsync(null);
        settings.Provider = settings.Providers.Single(p => p.Id == "google");

        await SaveKeyAsync(settings.Key, " app1 ", "a-secret");

        Assert.Equal([("google", "app1", "a-secret")], _services.Model.Keys);
        Assert.Equal("app1", settings.ModelServer.KeyName);
        settings.Provider = settings.Providers.Single(p => p.Id == "anthropic");
        Assert.Equal("", settings.ModelServer.KeyName);

        SettingsViewModel next = Create();
        await next.ListProvidersCommand.ExecuteAsync(null);
        next.Provider = next.Providers.Single(p => p.Id == "google");
        Assert.Equal(("app1", "google"), (next.ModelServer.KeyName, next.Provider.Label));
        next.Key.ToggleCommand.Execute(null);
        Assert.Equal("app1", next.Key.Name);
        Assert.False(next.Key.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_name_alone_uses_a_key_that_is_already_saved()
    {
        _services.Model.Keys.Add(("anthropic", "app1", "a-secret"));
        SettingsViewModel settings = Create();
        await settings.ListProvidersCommand.ExecuteAsync(null);
        settings.Provider = settings.Providers.Single(p => p.Id == "anthropic");

        await SaveKeyAsync(settings.Key, "other", key: null);
        Assert.Contains("no saved key with this name", settings.ModelMessage, StringComparison.Ordinal);
        Assert.Equal((true, ""), (settings.Key.IsOpen, settings.ModelServer.KeyName));

        settings.Key.Name = "app1";
        await settings.Key.SaveCommand.ExecuteAsync(null);
        Assert.Equal((false, "app1"), (settings.Key.IsOpen, settings.ModelServer.KeyName));

        await SaveKeyAsync(settings.Key, name: null, key: null);
        Assert.Equal((false, ""), (settings.Key.IsOpen, settings.ModelServer.KeyName));
        Assert.Null(_services.Settings.Load().KeyNames);
        Assert.Single(_services.Model.Keys);
    }

    [Theory]
    [InlineData("App1")]
    [InlineData("my app")]
    [InlineData("../app")]
    public async Task A_key_name_that_the_tool_refuses_saves_nothing(string name)
    {
        SettingsViewModel settings = Create();

        await SaveKeyAsync(settings.Key, name, "a-secret");

        Assert.Contains("only lowercase letters", settings.ModelMessage, StringComparison.Ordinal);
        Assert.Empty(_services.Model.Keys);
        Assert.True(settings.Key.IsOpen);
    }

    [Fact]
    public async Task Each_speech_server_has_its_own_key_name_and_can_go_back_to_none()
    {
        SettingsViewModel settings = Create();
        SpeechServerViewModel server = settings.CloneServer;
        server.IsManaged = false;

        await SaveKeyAsync(server.Key, "app1", "a-secret");

        Assert.Equal([("vllm", "app1", "a-secret")], _services.Speech.Keys);
        Assert.Equal(("app1", ""), (Create().CloneServer.Server.KeyName, settings.DesignServer.Server.KeyName));

        await SaveKeyAsync(server.Key, name: "", key: null);
        Assert.Equal((false, ""), (server.Key.IsOpen, server.Server.KeyName));
    }

    private static Task SaveKeyAsync(ApiKeyViewModel box, string? name, string? key)
    {
        if (!box.IsOpen)
        {
            box.ToggleCommand.Execute(null);
        }

        box.Name = name;
        box.Text = key;
        return box.SaveCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task A_key_that_the_user_typed_does_not_go_to_another_provider()
    {
        SettingsViewModel settings = Create();
        await settings.ListProvidersCommand.ExecuteAsync(null);
        settings.Provider = settings.Providers.Single(p => p.Id == "google");
        settings.Key.ToggleCommand.Execute(null);
        settings.Key.Text = "a-secret";

        settings.Provider = settings.Providers.Single(p => p.Id == "anthropic");
        Assert.Null(settings.Key.Text);
        Assert.False(settings.Key.IsOpen);

        settings.Key.ToggleCommand.Execute(null);
        settings.Key.Text = "a-secret";
        settings.Key.ToggleCommand.Execute(null);

        Assert.Null(settings.Key.Text);
    }

    [Fact]
    public async Task The_server_list_is_read_only_when_the_speech_tab_opens()
    {
        var main = new MainViewModel(_services, _dialogs);
        await main.OpenSettingsCommand.ExecuteAsync(null);
        Assert.Equal(0, _services.Servers.Looks);

        main.Settings.Tab = SettingsViewModel.SpeechTab;

        Assert.Equal(1, _services.Servers.Looks);
        Assert.Equal([FakeServerManager.Design], main.Settings.DesignServer.Names);
        Assert.Equal([FakeServerManager.Clone], main.Settings.CloneServer.Names);
    }

    [Fact]
    public async Task Each_speech_model_has_its_own_server()
    {
        SettingsViewModel settings = Create();
        await settings.ListServersCommand.ExecuteAsync(null);

        settings.DesignServer.Name = $" {FakeServerManager.Design} ";
        settings.CloneServer.IsManaged = false;
        settings.CloneServer.Address = " https://192.0.2.10 ";

        SettingsViewModel next = Create();
        Assert.Equal(FakeServerManager.Design, next.DesignServer.Name);
        Assert.Equal((true, false), (next.DesignServer.UsesManager, next.DesignServer.HasAddress));
        Assert.Equal((false, true), (next.CloneServer.UsesManager, next.CloneServer.HasAddress));
        Assert.Equal("https://192.0.2.10", next.CloneServer.Address);
    }

    [Fact]
    public void TTS_ServerManager_is_not_asked_when_no_server_uses_it()
    {
        SettingsViewModel settings = Create();
        settings.DesignServer.IsManaged = false;
        settings.CloneServer.IsManaged = false;

        settings.Tab = SettingsViewModel.SpeechTab;
        Assert.Equal(0, _services.Servers.Looks);

        settings.CloneServer.IsManaged = true;
        Assert.Equal(1, _services.Servers.Looks);
        Assert.Equal([FakeServerManager.Clone], settings.CloneServer.Names);
    }

    [Fact]
    public async Task A_chosen_server_that_is_gone_stays_with_a_message()
    {
        _services.Settings.Save(new AppSettings { DesignServer = new SpeechServer { Name = "Old" } });
        SettingsViewModel settings = Create();
        _services.Servers.Servers.RemoveAll(s => s.Name == FakeServerManager.Clone);

        await settings.ListServersCommand.ExecuteAsync(null);

        Assert.Equal("Old", settings.DesignServer.Name);
        Assert.Contains("no server Old", settings.DesignServer.Message, StringComparison.Ordinal);
        Assert.Contains("the model Base", settings.CloneServer.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_speech_provider_shows_the_models_that_can_do_the_job_and_picks_one()
    {
        _services.Speech.ProviderModels = new Dictionary<string, string[]>
        {
            ["openrouter"] = ["elevenlabs/eleven-v4", "qwen/qwen-audio-3.1-tts-next"],
            ["vllm"] = ["my/Base", "my/VoiceDesign"],
        };

        SettingsViewModel settings = Create();
        settings.Tab = SettingsViewModel.SpeechTab;
        SpeechServerViewModel server = settings.CloneServer;
        Assert.Equal(["openrouter", "vllm", "kokoro"], server.Providers.Select(p => p.Label));
        Assert.Equal(("vllm", true, true), (server.Provider.Id, server.CanBeManaged, server.UsesManager));

        Choose(server, "openrouter");

        Assert.Equal((false, false, false), (server.CanBeManaged, server.UsesManager, server.HasAddress));
        Assert.Equal(["qwen/qwen-audio-3.1-tts-next"], server.Models);
        Assert.Equal("qwen/qwen-audio-3.1-tts-next", server.Model);
        Assert.Null(server.Message);
        Assert.Contains("openrouter", server.ProviderHint, StringComparison.Ordinal);
        Assert.True(settings.DesignServer.UsesManager);
        Assert.Equal(("openrouter", server.Model), (Create().CloneServer.Provider.Id, Create().CloneServer.Model));

        Choose(server, "vllm");
        Assert.True(server.UsesManager);
        server.IsManaged = false;
        Assert.Equal("my/Base", server.Model);

        server.Model = " my-voices ";
        await server.ListModelsCommand.ExecuteAsync(null);
        Assert.Equal("my-voices", server.Model);
        Assert.Contains("does not have my-voices", server.Message, StringComparison.Ordinal);

        server.IsManaged = true;
        Assert.Null(server.Message);
    }

    private static void Choose(SpeechServerViewModel server, string provider) =>
        server.Provider = server.Providers.Single(p => p.Id == provider);

    [Fact]
    public async Task A_speech_provider_without_a_useful_model_says_so()
    {
        _services.Speech.ProviderModels = new Dictionary<string, string[]> { ["kokoro"] = ["kokoro"] };
        SpeechServerViewModel server = Create().DesignServer;
        await server.ListProvidersCommand.ExecuteAsync(null);

        Choose(server, "kokoro");

        Assert.Equal("", server.Model);
        Assert.Contains("kokoro has no model that can make a voice", server.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_speech_provider_without_a_key_says_so_until_the_user_saves_one()
    {
        _services.Speech.Providers[0] = new ModelProvider("openrouter", HasKey: false);
        _services.Speech.ProviderModels = new Dictionary<string, string[]> { ["openrouter"] = ["qwen/qwen-audio-3.1-tts-next"] };
        SpeechServerViewModel server = Create().DesignServer;
        await server.ListProvidersCommand.ExecuteAsync(null);
        Choose(server, "openrouter");
        Assert.Contains("no key for openrouter", server.Message, StringComparison.Ordinal);
        Assert.Empty(server.Models);

        server.Key.ToggleCommand.Execute(null);
        server.Key.Text = " a-secret ";
        _services.Speech.ProviderError = new DataException("The key store failed.", innerException: null);
        await server.Key.SaveCommand.ExecuteAsync(null);
        Assert.Equal("The key store failed.", server.Message);
        Assert.True(server.Key.IsOpen);

        _services.Speech.ProviderError = null;
        await server.Key.SaveCommand.ExecuteAsync(null);

        Assert.Equal(("openrouter", "", "a-secret"), _services.Speech.Keys[^1]);
        Assert.False(server.Key.IsOpen);
        Assert.Equal("openrouter", server.Provider.Label);
        Assert.Equal("qwen/qwen-audio-3.1-tts-next", server.Model);
        Assert.Null(server.Message);
    }

    [Fact]
    public async Task The_server_manager_opens_and_a_failure_says_why()
    {
        SettingsViewModel settings = Create();
        await settings.OpenServerManagerCommand.ExecuteAsync(null);
        Assert.Equal(["open"], _services.Servers.Commands);

        _services.Servers.Error = new DataException("The program is missing.", innerException: null);
        await settings.OpenServerManagerCommand.ExecuteAsync(null);
        Assert.Equal("The program is missing.", settings.SpeechMessage);
        await settings.ListServersCommand.ExecuteAsync(null);

        Assert.Equal("The program is missing.", settings.SpeechMessage);
    }

    [Fact]
    public async Task Another_library_folder_shows_its_projects()
    {
        var main = new MainViewModel(_services, _dialogs);
        await main.StartCommand.ExecuteAsync(null);
        _services.Projects.CreateProject("From the other folder");
        _dialogs.PickedPath = "D:/library";

        await main.Settings.ChangeLibraryCommand.ExecuteAsync(null);

        Assert.Equal("D:/library", _services.Settings.Load().Library);
        Assert.Equal("From the other folder", main.SelectedProject);
    }
}
