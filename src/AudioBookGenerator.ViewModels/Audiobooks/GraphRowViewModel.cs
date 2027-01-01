using AudioBookGenerator.ViewModels.Books;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>A row of the graph: the title of a book, or a chapter.</summary>
public abstract partial class GraphRowViewModel : ObservableObject
{
    [ObservableProperty]
    private GraphTrack? _track;

    private protected GraphRowViewModel()
    {
    }

    public abstract string Title { get; }

    /// <summary>What a click on the row selects.</summary>
    internal abstract IReadOnlyList<ChapterViewModel> Chapters { get; }

    /// <summary>The chapters that have no other row: of a closed book all, of an open one none.</summary>
    internal abstract IReadOnlyList<ChapterViewModel> Covered { get; }
}
