using AudioBookGenerator.ViewModels.Characters;
using AudioBookGenerator.ViewModels.Interfaces;

namespace AudioBookGenerator.ViewModels.Tests;

internal sealed class FakeDialogs : IDialogs
{
    public bool Confirm { get; set; } = true;

    public List<string> Confirmations { get; } = [];

    public List<string> Copied { get; } = [];

    public List<string> Folders { get; } = [];

    public List<string> Files { get; } = [];

    /// <summary>The answers to the next questions for a text; an empty queue takes the text that the dialog starts with.</summary>
    public Queue<string?> Texts { get; } = [];

    /// <summary>The names to choose in the next lists; an empty queue is a cancel.</summary>
    public Queue<string> ChosenNames { get; } = [];

    /// <summary>The lists that the user could choose from.</summary>
    public List<ChoiceViewModel> Choices { get; } = [];

    /// <summary>What the settings dialog showed; null while nobody opened it.</summary>
    public SettingsViewModel? Settings { get; private set; }

    /// <summary>Null is a cancel.</summary>
    public string? PickedPath { get; set; }

    /// <summary>Empty is a cancel.</summary>
    public IReadOnlyList<string> PickedFiles { get; set; } = [];

    /// <summary>The answer of <see cref="PickFileAsync"/>. Null is a cancel.</summary>
    public string? PickedFile { get; set; }

    /// <summary>What the user does in the import dialog before the import. Null is a cancel.</summary>
    public Action<SampleImportViewModel>? Import { get; set; }

    /// <summary>The recordings that the import dialog showed.</summary>
    public List<SampleImportViewModel> Imports { get; } = [];

    /// <summary>The labels of the questions for a text.</summary>
    public List<string> Labels { get; } = [];

    public Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        Confirmations.Add(message);
        return Task.FromResult(Confirm);
    }

    public void Copy(string text) => Copied.Add(text);

    public void OpenFile(string path) => Files.Add(path);

    public void OpenFolder(string path) => Folders.Add(path);

    public Task<string?> AskTextAsync(string title, string label, string initialText, string confirmText)
    {
        Labels.Add(label);
        return Task.FromResult(Texts.TryDequeue(out string? text) ? text : initialText);
    }

    public Task ShowChoiceAsync(ChoiceViewModel choice)
    {
        Choices.Add(choice);
        if (ChosenNames.TryDequeue(out string? name))
        {
            choice.Selected = choice.Shown.First(i => i.Name == name);
            choice.ConfirmCommand.Execute(null);
        }

        return Task.CompletedTask;
    }

    public async Task ShowImportAsync(SampleImportViewModel import)
    {
        Imports.Add(import);
        if (Import is not null)
        {
            Import(import);
            await import.ConfirmCommand.ExecuteAsync(null);
        }
    }

    public Task<IReadOnlyList<string>> PickFilesAsync(string title, IReadOnlyList<string> extensions) => Task.FromResult(PickedFiles);

    public Task<string?> PickFileAsync(string title, string kind, IReadOnlyList<string> extensions) => Task.FromResult(PickedFile);

    public Task ShowSettingsAsync(SettingsViewModel settings)
    {
        Settings = settings;
        return Task.CompletedTask;
    }

    public Task<string?> PickFolderAsync(string title) => Task.FromResult(PickedPath);
}
