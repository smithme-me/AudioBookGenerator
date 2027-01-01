namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The test prompt in the settings.</summary>
public sealed class ModelTestTests : IDisposable
{
    private readonly FakeServices _services = new();
    private readonly SettingsViewModel _settings;

    public ModelTestTests() => _settings = new SettingsViewModel(_services, new FakeDialogs()) { ModelName = "qwen" };

    private ModelTestViewModel Page => _settings.Test;

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task The_chosen_model_gets_the_prompt_and_its_answer_shows()
    {
        Page.Prompt = " Say hello ";

        await Page.SendCommand.ExecuteAsync(null);

        Assert.Equal(["Say hello"], _services.Model.Prompts);
        Assert.Equal(_settings.ModelServer, Assert.Single(_services.Model.Servers));
        Assert.Equal("qwen got: Say hello", Page.Answer);
        Assert.StartsWith("qwen answered in ", Page.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \n ")]
    public void An_empty_prompt_cannot_be_sent(string? prompt)
    {
        Page.Prompt = prompt;

        Assert.False(Page.SendCommand.CanExecute(null));
    }

    [Fact]
    public async Task Without_a_model_nothing_is_sent()
    {
        _settings.ModelName = "";
        Page.Prompt = "Hi";

        await Page.SendCommand.ExecuteAsync(null);

        Assert.Empty(_services.Model.Prompts);
        Assert.Equal("Choose a model first.", Page.Message);
    }

    [Fact]
    public async Task A_failure_shows_its_message_and_no_old_answer()
    {
        Page.Prompt = "Hi";
        await Page.SendCommand.ExecuteAsync(null);
        _services.Model.Error = new HttpRequestException("No connection.");

        await Page.SendCommand.ExecuteAsync(null);

        Assert.Null(Page.Answer);
        Assert.Contains("No connection.", Page.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_prompt_waits_for_its_turn_on_a_shared_graphics_card()
    {
        Page.Prompt = "Hi";
        using (_services.SpeechHost.Reserve())
        {
            await Page.SendCommand.ExecuteAsync(null);
        }

        Assert.Empty(_services.Model.Prompts);
        Assert.Contains("graphics card", Page.Message, StringComparison.Ordinal);

        await Page.SendCommand.ExecuteAsync(null);

        Assert.Single(_services.Model.Prompts);
    }

    [Fact]
    public async Task The_answer_has_the_name_of_the_model_that_was_asked()
    {
        var gate = new TaskCompletionSource();
        _services.Model.Gate = gate.Task;
        Page.Prompt = "Hi";
        Task send = Page.SendCommand.ExecuteAsync(null);
        Assert.Equal((true, null), (Page.SendCommand.IsRunning, Page.Message));

        _settings.ModelName = "gemma";
        gate.SetResult();
        await send;

        Assert.StartsWith("qwen answered", Page.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_stop_ends_the_request()
    {
        _services.Model.Gate = new TaskCompletionSource().Task;
        Page.Prompt = "Hi";
        Task send = Page.SendCommand.ExecuteAsync(null);

        Page.SendCancelCommand.Execute(null);
        await send;

        Assert.Null(Page.Answer);
        Assert.Null(Page.Message);
        Assert.True(Page.SendCommand.CanExecute(null));
    }
}
