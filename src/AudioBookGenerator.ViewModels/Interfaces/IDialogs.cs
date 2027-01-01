using AudioBookGenerator.ViewModels.Characters;

namespace AudioBookGenerator.ViewModels.Interfaces;

/// <summary>Windows and OS services that the view models ask for; the App project implements it.</summary>
public interface IDialogs
{
    Task<bool> ConfirmAsync(string title, string message, string confirmText);

    void Copy(string text);

    void OpenFolder(string path);

    /// <summary>In the program that the user has for this type of file.</summary>
    void OpenFile(string path);

    /// <summary>A text that is not empty, or null on cancel.</summary>
    Task<string?> AskTextAsync(string title, string label, string initialText, string confirmText);

    /// <summary>The answer is <see cref="ChoiceViewModel.Result"/>.</summary>
    Task ShowChoiceAsync(ChoiceViewModel choice);

    /// <summary>The answer is <see cref="SampleImportViewModel.Result"/>.</summary>
    Task ShowImportAsync(SampleImportViewModel import);

    /// <summary>The paths of files of these types, such as <c>epub</c>; empty on cancel.</summary>
    Task<IReadOnlyList<string>> PickFilesAsync(string title, IReadOnlyList<string> extensions);

    /// <summary>The path of one file, or null on cancel.</summary>
    /// <param name="title">The title of the dialog.</param>
    /// <param name="kind">The name of the file types together, such as <c>Audio</c>.</param>
    /// <param name="extensions">The file types, such as <c>mp3</c>.</param>
    Task<string?> PickFileAsync(string title, string kind, IReadOnlyList<string> extensions);

    /// <summary>Each change in the dialog is saved at once, so there is no answer.</summary>
    Task ShowSettingsAsync(SettingsViewModel settings);

    /// <summary>Null on cancel.</summary>
    Task<string?> PickFolderAsync(string title);
}
