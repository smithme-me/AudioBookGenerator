using AudioBookGenerator.ViewModels.Books;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>A chapter, with a point on the line of its narrator.</summary>
public sealed partial class ChapterRowViewModel : GraphRowViewModel
{
    /// <summary>The narrator, and the other voices of the graph that are in the chapter.</summary>
    [ObservableProperty]
    private string _tip = "";

    internal ChapterRowViewModel(ChapterViewModel chapter) => Chapter = chapter;

    public ChapterViewModel Chapter { get; }

    public override string Title => Chapter.Title;

    internal override IReadOnlyList<ChapterViewModel> Chapters => [Chapter];

    internal override IReadOnlyList<ChapterViewModel> Covered => Chapters;
}
