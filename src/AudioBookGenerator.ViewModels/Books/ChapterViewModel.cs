using System.Globalization;
using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Books;

/// <summary>A chapter file below its book, with a check mark for the next job.</summary>
public sealed partial class ChapterViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isChecked;

    internal ChapterViewModel(Book book, Chapter chapter)
    {
        Chapter = chapter;
        Reference = new ChapterRef(book.Title, chapter.Text.Title);
    }

    internal Chapter Chapter { get; }

    internal ChapterRef Reference { get; }

    /// <summary>The text for a search of names. It stays, because the graph of the voices searches it at each change.</summary>
    internal string SearchText => field ??= Quotes.Normalize(Chapter.Text.Text);

    internal Narrator Teller
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged(nameof(Narrator));
        }
    } = Core.Audiobooks.Narrator.Standard;

    /// <summary>Who tells the chapter; empty for the standard narrator.</summary>
    public string Narrator => Teller == Core.Audiobooks.Narrator.Standard ? "" : "Told by " + Teller.Label;

    /// <summary>Null when the chapter has no audio.</summary>
    internal string? AudioFile { get; init; }

    public bool HasAudio => AudioFile is not null;

    /// <summary>True when the text model read the chapter as it is now.</summary>
    public bool IsRead { get; init; }

    public string Title => Chapter.Text.Title;

    public string Words => Chapter.Words.ToString("N0", CultureInfo.CurrentCulture) + " words";
}
