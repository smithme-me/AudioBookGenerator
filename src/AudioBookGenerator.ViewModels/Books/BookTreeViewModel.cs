using System.Collections.ObjectModel;
using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Books;

/// <summary>The books of the project with their chapters. The checked chapters are the ones that the next job uses.</summary>
public sealed class BookTreeViewModel : ObservableObject
{
    private bool _isSetting;

    internal BookTreeViewModel()
    {
    }

    internal event EventHandler? ChecksChanged;

    public ObservableCollection<BookViewModel> Books { get; } = [];

    public bool IsEmpty => Books.Count == 0;

    /// <summary>For all books. Null when only some of the chapters are checked. The next click then checks all of them.</summary>
    public bool? IsChecked
    {
        get => Checks.Of(CheckedCount, Chapters.Count());
        set
        {
            bool isChecked = IsChecked is null || value == true;
            SetChecks(_ => isChecked);
        }
    }

    /// <summary>True when the next job leaves out a chapter.</summary>
    public bool IsPartial => !IsEmpty && IsChecked != true;

    public string Label => $"{CheckedCount} of {Chapters.Count()} chapters";

    internal IEnumerable<ChapterViewModel> Chapters => Books.SelectMany(b => b.Chapters);

    private int CheckedCount => Chapters.Count(c => c.IsChecked);

    internal static async Task<IReadOnlyList<BookChapters>> ReadAsync(IProjectStore store, string? project)
    {
        if (project is null)
        {
            return [];
        }

        var books = new List<BookChapters>();
        foreach (Book book in store.GetBooks(project))
        {
            books.Add(new BookChapters(book, await store.ReadChaptersAsync(project, book, CancellationToken.None)));
        }

        return books;
    }

    /// <summary>The books that have a checked chapter, with only these chapters.</summary>
    internal IReadOnlyList<BookChapters> GetChecked() =>
    [
        .. Books.Select(b => new BookChapters(b.Book, [.. b.Chapters.Where(c => c.IsChecked).Select(c => c.Chapter.Text)]))
            .Where(b => b.Chapters.Count > 0),
    ];

    /// <summary>A book stays open or closed. A new one is open when it is alone, or when only a part of it is checked.</summary>
    internal void Show(IReadOnlyList<BookViewModel> books)
    {
        var before = Books.ToDictionary(b => b.Title, b => b.IsExpanded, StringComparer.Ordinal);
        Books.Clear();
        foreach (BookViewModel book in books)
        {
            book.IsExpanded = before.GetValueOrDefault(book.Title, books.Count == 1 || book.IsChecked is null);
            book.ChecksChanged += (_, _) => ShowChecks();
            Books.Add(book);
        }

        OnPropertyChanged(nameof(IsEmpty));
        ShowChecks();
    }

    /// <summary>One notice for all books.</summary>
    internal void SetChecks(Func<BookViewModel, bool> isChecked)
    {
        _isSetting = true;
        foreach (BookViewModel book in Books)
        {
            book.SetChecks(isChecked(book));
        }

        _isSetting = false;
        ShowChecks();
    }

    /// <summary>As <see cref="SetChecks"/>, for a choice of chapters.</summary>
    internal void SetChapters(Func<ChapterViewModel, bool> isChecked)
    {
        _isSetting = true;
        foreach (BookViewModel book in Books)
        {
            book.SetChapters(isChecked);
        }

        _isSetting = false;
        ShowChecks();
    }

    private void ShowChecks()
    {
        if (_isSetting)
        {
            return;
        }

        OnPropertyChanged(nameof(IsChecked));
        OnPropertyChanged(nameof(IsPartial));
        OnPropertyChanged(nameof(Label));
        ChecksChanged?.Invoke(this, EventArgs.Empty);
    }
}
