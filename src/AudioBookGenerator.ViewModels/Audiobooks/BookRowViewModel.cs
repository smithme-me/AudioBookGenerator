using AudioBookGenerator.ViewModels.Books;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>The title of a book, above its chapters. A closed book hides them.</summary>
public sealed partial class BookRowViewModel : GraphRowViewModel
{
    private readonly Action _toggled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleTip))]
    private bool _isExpanded;

    internal BookRowViewModel(BookViewModel book, bool isExpanded, Action toggled)
    {
        Book = book;
        _isExpanded = isExpanded;
        _toggled = toggled;
    }

    public BookViewModel Book { get; }

    public string ToggleTip => IsExpanded ? "Hide the chapters" : "Show the chapters";

    public override string Title => Book.Title;

    internal override IReadOnlyList<ChapterViewModel> Chapters => Book.Chapters;

    internal override IReadOnlyList<ChapterViewModel> Covered => IsExpanded ? [] : Chapters;

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;

    partial void OnIsExpandedChanged(bool value) => _toggled();
}
