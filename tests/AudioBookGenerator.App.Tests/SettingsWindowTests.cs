using AudioBookGenerator.App.Views;
using AudioBookGenerator.Platform;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The settings as the user sees them.</summary>
public sealed class SettingsWindowTests
{
    private static SettingsWindow Open(TestWindow test)
    {
        var dialog = new SettingsWindow { DataContext = test.Main.Settings };
        dialog.Show();
        TestWindow.Settle();
        return dialog;
    }

    private static ComboBox Box(SettingsWindow dialog, string name) =>
        dialog.GetVisualDescendants().OfType<ComboBox>().Single(b => b.Name == name);

    private static ModelBox ModelBox(SettingsWindow dialog) =>
        dialog.GetVisualDescendants().OfType<ModelBox>().Single(b => b.Name == "TextModelBox");

    private static ListBox OpenList(ModelBox box)
    {
        box.FindControl<Button>("ListButton")?.Flyout?.ShowAt(box);
        TestWindow.Settle();
        return Assert.IsType<ListBox>(box.FindControl<ListBox>("ModelList"));
    }

    [AvaloniaFact]
    public async Task The_chosen_model_shows_before_and_after_the_server_gives_its_list()
    {
        using TestWindow test = await TestWindow.StartAsync();
        test.Main.Settings.Models.Add("qwen");
        test.Main.Settings.ModelName = "qwen";
        var gate = new TaskCompletionSource();
        test.Services.Model.ModelsGate = gate.Task;
        Task list = test.Main.Settings.ListModelsCommand.ExecuteAsync(null);
        SettingsWindow dialog = Open(test);
        Assert.Equal("qwen", ModelBox(dialog).Text);

        gate.SetResult();
        await list;
        TestWindow.Settle();

        Assert.Equal(["gemma", "qwen"], OpenList(ModelBox(dialog)).Items);
        Assert.Equal("qwen", ModelBox(dialog).Text);
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task The_chosen_model_shows_when_the_dialog_opens_again()
    {
        using TestWindow test = await TestWindow.StartAsync();
        test.Main.Settings.ModelName = "qwen";
        await test.Main.Settings.ListModelsCommand.ExecuteAsync(null);
        Open(test).Close();
        TestWindow.Settle();

        await test.Main.Settings.ListModelsCommand.ExecuteAsync(null);
        SettingsWindow dialog = Open(test);

        Assert.Equal("qwen", ModelBox(dialog).Text);
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task Connect_keeps_the_chosen_model_in_the_box()
    {
        using TestWindow test = await TestWindow.StartAsync();
        test.Main.Settings.ModelName = "qwen";
        await test.Main.Settings.ListModelsCommand.ExecuteAsync(null);
        SettingsWindow dialog = Open(test);

        await test.Main.Settings.FindModelsCommand.ExecuteAsync(null);
        TestWindow.Settle();

        Assert.Equal("qwen", ModelBox(dialog).Text);
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task A_typed_model_stays_after_connect_and_after_a_change_of_the_provider()
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsViewModel settings = test.Main.Settings;
        await settings.ListProvidersCommand.ExecuteAsync(null);
        SettingsWindow dialog = Open(test);

        ModelBox(dialog).Text = "typed";
        await settings.FindModelsCommand.ExecuteAsync(null);
        TestWindow.Settle();
        Assert.Equal(("typed", "typed"), (ModelBox(dialog).Text, settings.ModelName));

        ComboBox providers = Box(dialog, "ProviderBox");
        providers.SelectedItem = settings.Providers.Single(p => p.Id == "anthropic");
        TestWindow.Settle();
        Assert.Equal("", settings.ModelName);
        Assert.False(dialog.FindControl<ApiKeyView>("KeyView")?.IsEffectivelyVisible);
        dialog.FindControl<Button>("KeyButton")?.Command?.Execute(null);
        TestWindow.Settle();
        Assert.True(dialog.FindControl<ApiKeyView>("KeyView")?.IsEffectivelyVisible);
        ModelBox(dialog).Text = "gemma";
        providers.SelectedItem = settings.Providers.Single(p => p.Id == "ollama");
        TestWindow.Settle();

        Assert.Equal(("typed", "typed"), (ModelBox(dialog).Text, settings.ModelName));
        dialog.Close();
    }

    [AvaloniaTheory]
    [InlineData(10, false)]
    [InlineData(11, true)]
    public async Task Only_a_list_of_more_than_10_models_has_a_search(int count, bool hasSearch)
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsWindow dialog = await OpenWithModelsAsync(test, count);

        ListBox list = OpenList(ModelBox(dialog));

        Assert.Equal((count, hasSearch), (list.ItemCount, ModelBox(dialog).FindControl<TextBox>("ModelFilter")?.IsVisible));
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task The_search_shortens_the_list_and_a_click_chooses_the_model()
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsWindow dialog = await OpenWithModelsAsync(test, 12);
        ModelBox box = ModelBox(dialog);
        box.Text = "typed";
        ListBox list = OpenList(box);
        TextBox filter = Assert.IsType<TextBox>(box.FindControl<TextBox>("ModelFilter"));
        Assert.True(filter.IsFocused);

        filter.Text = "nothing (*";
        TestWindow.Settle();
        Assert.Equal((0, true), (list.ItemCount, box.FindControl<TextBlock>("NoModel")?.IsVisible));

        filter.Text = " MODEL-1 ";
        TestWindow.Settle();
        Assert.Equal(["maker/model-1", "maker/model-10", "maker/model-11", "maker/model-12"], list.Items);
        Assert.Equal("typed", test.Main.Settings.ModelName);

        TestWindow.ClickInPopup(Assert.IsType<ListBoxItem>(list.ContainerFromIndex(2)));
        Assert.Equal(("maker/model-11", "maker/model-11"), (box.Text, test.Main.Settings.ModelName));
        Assert.False(box.FindControl<Button>("ListButton")?.Flyout?.IsOpen);

        Assert.Equal((12, "maker/model-11"), (OpenList(box).ItemCount, list.SelectedItem));
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task The_keyboard_opens_the_list_and_chooses_a_model()
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsWindow dialog = await OpenWithModelsAsync(test, 12);
        ModelBox box = ModelBox(dialog);
        box.FindControl<TextBox>("NameField")?.Focus();
        dialog.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, keySymbol: null);
        TestWindow.Settle();
        ListBox list = Assert.IsType<ListBox>(box.FindControl<ListBox>("ModelList"));
        TopLevel popup = Assert.IsAssignableFrom<TopLevel>(TopLevel.GetTopLevel(list));

        popup.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, keySymbol: null);
        popup.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, keySymbol: null);
        popup.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, keySymbol: null);
        TestWindow.Settle();

        Assert.Equal("maker/model-2", test.Main.Settings.ModelName);
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task An_open_list_shows_the_models_of_a_late_answer()
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsWindow dialog = Open(test);
        ListBox list = OpenList(ModelBox(dialog));
        Assert.Empty(list.Items);

        await test.Main.Settings.ListModelsCommand.ExecuteAsync(null);
        TestWindow.Settle();

        Assert.Equal(["gemma", "qwen"], list.Items);
        dialog.Close();
    }

    private static async Task<SettingsWindow> OpenWithModelsAsync(TestWindow test, int count)
    {
        test.Services.Model.Models.Clear();
        test.Services.Model.Models.AddRange(Enumerable.Range(1, count).Select(i => $"maker/model-{i}"));
        await test.Main.Settings.ListModelsCommand.ExecuteAsync(null);
        return Open(test);
    }

    [AvaloniaFact]
    public async Task The_choice_to_share_the_graphics_card_shows_only_without_an_address()
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsWindow dialog = Open(test);
        CheckBox shares = dialog.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "SharesCardBox");
        TextBlock hint = dialog.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "AddressHintText");
        Assert.Equal((true, true, false), (shares.IsChecked, shares.IsEffectivelyVisible, hint.IsEffectivelyVisible));

        shares.IsChecked = false;
        dialog.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "ModelAddressBox").Text = "http://localhost:11434";
        TestWindow.Settle();

        Assert.False(test.Services.Settings.Load().SharesCard);
        Assert.Equal((false, true), (shares.IsEffectivelyVisible, hint.IsEffectivelyVisible));
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task The_thinking_tab_has_a_choice_for_each_job()
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsWindow dialog = OpenTab(test, 1);
        ItemsControl rows = Assert.IsType<ItemsControl>(dialog.FindControl<ItemsControl>("ThinkingRows"));
        ComboBox[] boxes = [.. rows.GetVisualDescendants().OfType<ComboBox>()];
        Assert.Equal(test.Main.Settings.Thinking.Count, boxes.Length);
        Assert.All(boxes, b => Assert.Equal("Model default", b.SelectedItem));

        boxes[^1].SelectedItem = "High";
        TestWindow.Settle();

        Assert.Equal([.. Enumerable.Repeat(0, boxes.Length - 1), 4], test.Main.Settings.Thinking.Select(t => t.Index));
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task Enter_sends_the_test_prompt_and_the_answer_shows()
    {
        using TestWindow test = await TestWindow.StartAsync();
        test.Main.Settings.ModelName = "qwen";
        SettingsWindow dialog = Open(test);
        ModelTestView view = dialog.GetVisualDescendants().OfType<ModelTestView>().Single();
        Assert.False(view.FindControl<TextBox>("AnswerBox")?.IsVisible);

        view.FindControl<TextBox>("PromptBox")?.Focus();
        dialog.KeyTextInput("Say hello");
        dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, keySymbol: null);
        TestWindow.Settle();

        Assert.Equal("qwen got: Say hello", view.FindControl<TextBox>("AnswerBox")?.Text);
        Assert.Equal((true, false), (view.FindControl<Button>("SendButton")?.IsVisible, view.FindControl<Button>("StopButton")?.IsVisible));
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task Loading_shows_only_until_the_answer_arrives()
    {
        using TestWindow test = await TestWindow.StartAsync();
        test.Main.Settings.ModelName = "qwen";
        var gate = new TaskCompletionSource();
        test.Services.Model.Gate = gate.Task;
        SettingsWindow dialog = Open(test);
        ModelTestView view = dialog.GetVisualDescendants().OfType<ModelTestView>().Single();
        StackPanel loading = Assert.IsType<StackPanel>(view.FindControl<StackPanel>("LoadingText"));
        Assert.False(loading.IsVisible);

        test.Main.Settings.Test.Prompt = "Hi";
        Task send = test.Main.Settings.Test.SendCommand.ExecuteAsync(null);
        TestWindow.Settle();
        Assert.Equal((true, false), (loading.IsEffectivelyVisible, view.FindControl<TextBlock>("TestMessage")?.IsVisible));

        gate.SetResult();
        await send;
        TestWindow.Settle();
        Assert.Equal((false, true), (loading.IsVisible, view.FindControl<TextBlock>("TestMessage")?.IsVisible));
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task The_speech_tab_reads_the_servers_and_each_server_has_its_own_choice()
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsViewModel settings = test.Main.Settings;
        SettingsWindow dialog = OpenSpeech(test);
        Assert.Equal(1, test.Services.Servers.Looks);
        Assert.Equal(1, Part<ComboBox>(dialog, "CloneServerView", "NameBox").ItemCount);
        Assert.False(Part<TextBox>(dialog, "CloneServerView", "AddressBox").IsEffectivelyVisible);

        Assert.False(Part<Button>(dialog, "CloneServerView", "SpeechKeyButton").IsEffectivelyVisible);

        Part<CheckBox>(dialog, "CloneServerView", "ManagedBox").IsChecked = false;
        TestWindow.Settle();

        Assert.Equal((true, false), (settings.DesignServer.UsesManager, settings.CloneServer.UsesManager));
        Assert.True(Part<TextBox>(dialog, "CloneServerView", "AddressBox").IsEffectivelyVisible);
        Assert.True(Part<ModelBox>(dialog, "CloneServerView", "SpeechModelBox").IsEffectivelyVisible);
        Assert.False(Part<ComboBox>(dialog, "CloneServerView", "NameBox").IsEffectivelyVisible);
        Assert.True(Part<ComboBox>(dialog, "DesignServerView", "NameBox").IsEffectivelyVisible);

        ComboBox providers = Part<ComboBox>(dialog, "CloneServerView", "SpeechProviderBox");
        Assert.Equal((3, "vllm"), (providers.ItemCount, (providers.SelectedItem as ProviderViewModel)?.Id));
        providers.SelectedItem = settings.CloneServer.Providers.Single(p => p.Id == "openrouter");
        TestWindow.Settle();

        Assert.False(Part<CheckBox>(dialog, "CloneServerView", "ManagedBox").IsEffectivelyVisible);
        Assert.False(Part<TextBox>(dialog, "CloneServerView", "AddressBox").IsEffectivelyVisible);
        Assert.True(Part<ModelBox>(dialog, "CloneServerView", "SpeechModelBox").IsEffectivelyVisible);

        Part<Button>(dialog, "CloneServerView", "SpeechKeyButton").Command?.Execute(null);
        TestWindow.Settle();
        Assert.True(Part<TextBox>(dialog, "CloneServerView", "ApiKeyBox").IsFocused);
        dialog.Close();
    }

    [AvaloniaFact]
    public async Task A_typed_server_stays_after_a_refresh_and_an_empty_field_is_automatic()
    {
        using TestWindow test = await TestWindow.StartAsync();
        SettingsViewModel settings = test.Main.Settings;
        SettingsWindow dialog = OpenSpeech(test);
        ComboBox names = Part<ComboBox>(dialog, "DesignServerView", "NameBox");
        TextBox field = names.GetVisualDescendants().OfType<TextBox>().Single();
        field.Focus();
        foreach (char key in "My - own")
        {
            dialog.KeyTextInput(key.ToString());
        }

        Button refresh = Part<Button>(dialog, "DesignServerView", "RefreshButton");
        refresh.Command?.Execute(null);
        TestWindow.Settle();
        Assert.Equal(2, test.Services.Servers.Looks);
        Assert.Equal(("My - own", "My - own"), (field.Text, settings.DesignServer.Name));

        names.SelectedIndex = 0;
        TestWindow.Settle();
        Assert.Equal((FakeServerManager.Design, FakeServerManager.Design), (field.Text, settings.DesignServer.Name));
        test.Services.Servers.Servers.Clear();
        refresh.Command?.Execute(null);
        TestWindow.Settle();
        Assert.Equal(FakeServerManager.Design, settings.DesignServer.Name);

        field.Text = "";
        TestWindow.Settle();
        Assert.Equal("", settings.DesignServer.Name);
        dialog.Close();
    }

    [AvaloniaTheory]
    [InlineData(0, true)]
    [InlineData(ProgramResult.NotFound, false)]
    public async Task The_audio_tab_offers_other_types_or_the_page_of_ffmpeg(int exitCode, bool isInstalled)
    {
        using TestWindow test = await TestWindow.StartAsync();
        test.Services.Programs.Result = new ProgramResult(exitCode, "", "");
        SettingsWindow dialog = OpenTab(test, SettingsViewModel.AudioTab);

        Assert.Equal((0, isInstalled), (Box(dialog, "FormatBox").SelectedIndex, Box(dialog, "FormatBox").IsEffectivelyEnabled));
        HyperlinkButton link = dialog.GetVisualDescendants().OfType<HyperlinkButton>().Single();
        Assert.Equal(!isInstalled, link.IsEffectivelyVisible);
        Assert.Equal("ffmpeg.org", link.NavigateUri?.Host);
        dialog.Close();
    }

    private static SettingsWindow OpenSpeech(TestWindow test) => OpenTab(test, SettingsViewModel.SpeechTab);

    private static SettingsWindow OpenTab(TestWindow test, int tab)
    {
        SettingsWindow dialog = Open(test);
        dialog.FindControl<TabControl>("SettingsTabs")?.SelectedIndex = tab;
        TestWindow.Settle();
        return dialog;
    }

    private static T Part<T>(SettingsWindow dialog, string view, string name)
        where T : Control =>
        dialog.GetVisualDescendants().OfType<SpeechServerView>().Single(v => v.Name == view)
            .GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
}
