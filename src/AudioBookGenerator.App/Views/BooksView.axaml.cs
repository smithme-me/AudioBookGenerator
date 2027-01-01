using AudioBookGenerator.ViewModels.Books;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace AudioBookGenerator.App.Views;

internal sealed partial class BooksView : UserControl
{
    private const string DropClass = "drop";

    public BooksView()
    {
        InitializeComponent();
        DragDrop.AddDragOverHandler(this, (_, e) => ShowDrop(e));
        DragDrop.AddDragLeaveHandler(this, (_, _) => DropZone.Classes.Remove(DropClass));
        DragDrop.AddDropHandler(this, (_, e) => Drop(e));
    }

    /// <summary>With Shift, the click selects a range.</summary>
    private void OnBookClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is BooksViewModel books && sender is RowButton { DataContext: BookViewModel book } tile)
        {
            (tile.IsRange ? books.SelectRangeCommand : books.ToggleBookCommand).Execute(book);
        }
    }

    private void ShowDrop(DragEventArgs e)
    {
        bool canImport = e.DataTransfer.Contains(DataFormat.File) && DataContext is BooksViewModel { Run.IsIdle: true };
        e.DragEffects = canImport ? DragDropEffects.Copy : DragDropEffects.None;
        DropZone.Classes.Set(DropClass, canImport);
    }

    private void Drop(DragEventArgs e)
    {
        DropZone.Classes.Remove(DropClass);
        string[] paths = [.. (e.DataTransfer.TryGetFiles() ?? []).Select(f => f.TryGetLocalPath()).OfType<string>()];
        if (DataContext is BooksViewModel books && books.ImportFilesCommand.CanExecute(paths))
        {
            books.ImportFilesCommand.Execute(paths);
        }
    }
}
