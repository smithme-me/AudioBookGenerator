using AudioBookGenerator.App.Views;
using AudioBookGenerator.Platform;
using AudioBookGenerator.ViewModels;
using AudioBookGenerator.ViewModels.Characters;
using AudioBookGenerator.ViewModels.Interfaces;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;

namespace AudioBookGenerator.App;

internal sealed class Dialogs(Window owner, IErrorLog log) : IDialogs
{
    /// <summary>The open dialog, such as the settings, or else the main window.</summary>
    private Window Top => owner.OwnedWindows.Count == 0 ? owner : owner.OwnedWindows[^1];

    public Task<bool> ConfirmAsync(string title, string message, string confirmText) =>
        new ConfirmWindow(title, message, confirmText).ShowDialog<bool>(owner);

    public void Copy(string text)
    {
        if (owner.Clipboard is { } clipboard)
        {
            EventTask.FireAndForget(clipboard.SetTextAsync(text), ex => log.Write("Copy", ex));
        }
    }

    public void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        EventTask.FireAndForget(owner.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path)), ex => log.Write("Open " + path, ex));
    }

    public void OpenFile(string path) =>
        EventTask.FireAndForget(owner.Launcher.LaunchFileInfoAsync(new FileInfo(path)), ex => log.Write("Open " + path, ex));

    public Task<string?> AskTextAsync(string title, string label, string initialText, string confirmText) =>
        new TextWindow(title, label, initialText, confirmText).ShowDialog<string?>(owner);

    public Task ShowChoiceAsync(ChoiceViewModel choice) => new ChoiceWindow { DataContext = choice }.ShowDialog(owner);

    public Task ShowImportAsync(SampleImportViewModel import) => new ImportSampleWindow { DataContext = import }.ShowDialog(owner);

    public Task ShowSettingsAsync(SettingsViewModel settings) => new SettingsWindow { DataContext = settings }.ShowDialog(owner);

    public Task<IReadOnlyList<string>> PickFilesAsync(string title, IReadOnlyList<string> extensions) =>
        PickAsync(title, "Books", extensions, allowMultiple: true);

    public async Task<string?> PickFileAsync(string title, string kind, IReadOnlyList<string> extensions)
    {
        IReadOnlyList<string> files = await PickAsync(title, kind, extensions, allowMultiple: false);
        return files.Count == 0 ? null : files[0];
    }

    private async Task<IReadOnlyList<string>> PickAsync(string title, string kind, IReadOnlyList<string> extensions, bool allowMultiple)
    {
        IReadOnlyList<IStorageFile> files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = allowMultiple,
            FileTypeFilter = [new FilePickerFileType(kind) { Patterns = [.. extensions.Select(e => "*." + e)] }],
        });

        return [.. files.Select(f => f.TryGetLocalPath()).OfType<string>()];
    }

    public async Task<string?> PickFolderAsync(string title)
    {
        IReadOnlyList<IStorageFolder> folders = await Top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }
}
