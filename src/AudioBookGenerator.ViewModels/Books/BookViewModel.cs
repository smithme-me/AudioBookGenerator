using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Books;

/// <summary>A book in the tree, with its chapters below it.</summary>
public sealed partial class BookViewModel : ObservableObject, IShelfItem
{
    private bool _isSetting;

    [ObservableProperty]
    private bool _isExpanded;

    /// <summary>True while the book is selected on the Books page, whose drawer then shows it.</summary>
    [ObservableProperty]
    private bool _isSelected;

    internal BookViewModel(Book book, IReadOnlyList<ChapterViewModel> chapters)
    {
        Book = book;
        Chapters = chapters;
        foreach (ChapterViewModel chapter in chapters)
        {
            chapter.PropertyChanged += (_, e) => OnChapterChanged(e.PropertyName);
        }

        Alone = [this];
    }

    internal event EventHandler? ChecksChanged;

    internal Book Book { get; }

    public string Title => Book.Title;

    /// <summary>For a command that takes a list of books.</summary>
    public IReadOnlyList<BookViewModel> Alone { get; }

    public IReadOnlyList<ChapterViewModel> Chapters { get; }

    public string Summary => Chapters.Count == 1 ? "1 chapter" : $"{Chapters.Count} chapters";

    /// <summary>Null when only some of the chapters are checked. The next click then checks all of them.</summary>
    public bool? IsChecked
    {
        get => Checks.Of(Chapters.Count(c => c.IsChecked), Chapters.Count);
        set => SetChecks(IsChecked is null || value == true);
    }

    [RelayCommand]
    private void ToggleChapters() => IsExpanded = !IsExpanded;

    internal void SetChecks(bool isChecked) => SetChapters(_ => isChecked);

    /// <summary>One notice for all chapters.</summary>
    internal void SetChapters(Func<ChapterViewModel, bool> isChecked)
    {
        _isSetting = true;
        foreach (ChapterViewModel chapter in Chapters)
        {
            chapter.IsChecked = isChecked(chapter);
        }

        _isSetting = false;
        OnChapterChanged(nameof(ChapterViewModel.IsChecked));
    }

    private void OnChapterChanged(string? property)
    {
        if (property == nameof(ChapterViewModel.IsChecked) && !_isSetting)
        {
            OnPropertyChanged(nameof(IsChecked));
            ChecksChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
