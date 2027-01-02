using System.Collections.ObjectModel;
using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.ViewModels.Books;
using AudioBookGenerator.ViewModels.Characters;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>
/// The chapters from the first to the last, beside a line for each speaker. The narration is a path through the
/// lines. The selected chapters are the checked ones of the tree, so the next job uses them.
/// </summary>
public sealed partial class VoiceGraphViewModel : ObservableObject
{
    private const int MostInTip = 12;

    private readonly BookTreeViewModel _tree;
    private readonly ICastPage _cast;
    private IReadOnlyList<VoiceLane> _all = [];
    private BookRowViewModel[] _books = [];
    private ChapterRowViewModel[] _chapters = [];
    private GraphRowViewModel? _anchor;
    private GraphRowViewModel? _start;

    /// <summary>The speaker whose line the user clicked, while its card is open.</summary>
    [ObservableProperty]
    private SpeakerCardViewModel? _card;

    internal VoiceGraphViewModel(BookTreeViewModel tree, ICastPage cast)
    {
        _tree = tree;
        _cast = cast;
        Filter = new SpeakerFilterViewModel(ShowGraph);
    }

    /// <summary>The rows that show: a closed book hides those of its chapters.</summary>
    public ObservableCollection<GraphRowViewModel> Rows { get; } = [];

    public SpeakerFilterViewModel Filter { get; }

    /// <summary>How many lines show.</summary>
    public int LaneCount => Filter.GetShown().Count;

    public string AddLabel => GetShownInBooks().Count == 1 ? "Add character" : "Add characters";

    /// <summary>The characters that the books name, also those without a profile.</summary>
    internal IReadOnlyList<NamedCharacter> Named { get; set; } = [];

    /// <summary>
    /// A click selects only this row, or with a key adds it, or selects all from the last click to it. A click on a row that is
    /// selected takes only this row out.
    /// </summary>
    public void Select(GraphRowViewModel row, bool isAdded, bool isRange)
    {
        GraphRowViewModel anchor = isRange ? _anchor ?? row : row;
        HashSet<ChapterViewModel> chosen = [.. anchor == row ? row.Chapters : ChaptersBetween(anchor, row)];
        bool isRemoved = !isRange && chosen.All(c => c.IsChecked);
        bool isKept = isAdded || isRemoved;
        _anchor = anchor;
        _tree.SetChapters(c => chosen.Contains(c) ? !isRemoved : isKept && c.IsChecked);
    }

    /// <summary>For a menu on the row: a selection that has the row stays.</summary>
    public void SelectForMenu(GraphRowViewModel row)
    {
        if (!row.Chapters.Any(c => c.IsChecked))
        {
            Select(row, isAdded: false, isRange: false);
        }
    }

    /// <summary>True for the row that the page scrolls to when it opens, but not when the user opens a book.</summary>
    public bool IsStart(GraphRowViewModel row) => row == _start;

    public void OpenCard(LaneViewModel lane)
    {
        int told = _tree.Chapters.Count(c => c.Teller.Speaker == lane.Name);
        Card = new SpeakerCardViewModel(lane, _all[lane.Number], told, _tree.Chapters.Count());
    }

    public void CloseCard() => Card = null;

    /// <summary>The characters whose lines show, with their names in the lists of the books.</summary>
    internal IReadOnlyList<string> GetShownInBooks() =>
        [.. Filter.GetShown().Select(l => _all[l.Number].InBooks?.Cast.Name).OfType<string>()];

    /// <summary>For another project: the filter starts again, and the books are open.</summary>
    internal void Forget()
    {
        Filter.Forget();
        _books = [];
        _chapters = [];
    }

    /// <summary>A row that stays the same keeps its focus and its place under the pointer.</summary>
    internal void Show()
    {
        MakeRows();
        ToldChapter[] chapters = [.. _tree.Chapters.Select(c => new ToldChapter(c.Reference, c.SearchText, c.Teller))];
        _all = VoiceLanes.Of(_cast.GetCharacters(), chapters, Named);
        Filter.Show([.. _all.Select(LaneOf)]);
        ShowGraph();
        _start = Rows.OfType<ChapterRowViewModel>().FirstOrDefault(r => r.Chapter.IsChecked);
    }

    private static LaneViewModel LaneOf(VoiceLane lane, int number)
    {
        string otherNames = string.Join(", ", (lane.InBooks?.Cast.Keys ?? []).Where(k => k != lane.Name));
        int level = (int)(lane.InBooks?.Importance ?? 0);
        return new LaneViewModel(number, lane.Name, lane.HasVoice, lane.IsInUse || number == 0, lane.InBooks?.Cast.Count, level, otherNames);
    }

    private void OnBookToggled()
    {
        _start = null;
        ShowGraph();
    }

    private void MakeRows()
    {
        if (_tree.Chapters.SequenceEqual(_chapters.Select(r => r.Chapter)))
        {
            return;
        }

        string[] closed = [.. _books.Where(b => !b.IsExpanded).Select(b => b.Title)];
        _anchor = null;
        _books = [.. _tree.Books.Select(b => new BookRowViewModel(b, !closed.Contains(b.Title), OnBookToggled))];
        _chapters = [.. _tree.Chapters.Select(c => new ChapterRowViewModel(c))];
    }

    private void ShowGraph()
    {
        ILookup<string, ChapterRowViewModel> chapters = _chapters.ToLookup(r => r.Chapter.Reference.Book, StringComparer.Ordinal);
        TreeNodes.Show(Rows, [.. _books.SelectMany(b => (b.IsExpanded ? chapters[b.Title] : []).Prepend<GraphRowViewModel>(b))]);
        OnPropertyChanged(nameof(LaneCount));
        OnPropertyChanged(nameof(AddLabel));
        foreach (ChapterRowViewModel row in _chapters)
        {
            row.Tip = TipOf(row.Chapter, _all);
        }

        ShowTracks();
    }

    private void ShowTracks()
    {
        IReadOnlyList<LaneViewModel> lanes = Filter.GetShown();
        string[] names = [.. lanes.Select(l => l.Name)];
        GraphPlace[] places = [.. Rows.Select(PlaceOf)];
        IReadOnlySet<int>[] found = [.. lanes.Select(l => RowsOf(_all[l.Number]))];
        IReadOnlyList<GraphTrack> tracks = GraphTrack.Of(places, lanes, found);
        for (int i = 0; i < Rows.Count; i++)
        {
            Rows[i].Track = tracks[i];
        }

        GraphPlace PlaceOf(GraphRowViewModel row)
        {
            int teller = row.Covered is [.., { } last] ? Array.IndexOf(names, last.Teller.Speaker) : -1;
            return new GraphPlace(row is ChapterRowViewModel, row.Covered.Count > 0, teller < 0 ? null : teller);
        }
    }

    private HashSet<int> RowsOf(VoiceLane lane) =>
        [.. Enumerable.Range(0, Rows.Count).Where(i => Rows[i].Covered.Any(c => lane.Chapters.Contains(c.Reference)))];

    private static string TipOf(ChapterViewModel chapter, IEnumerable<VoiceLane> lanes)
    {
        VoiceLane[] others = [.. lanes.Where(l => l.Chapters.Contains(chapter.Reference) && l.Name != chapter.Teller.Speaker)];
        string voiced = ListOf("Also in the chapter", others.Where(l => l.HasVoice));
        string voiceless = ListOf("Without a voice", others.Where(l => !l.HasVoice));
        return $"Told by {chapter.Teller.Label}{voiced}{voiceless}";
    }

    private static string ListOf(string title, IEnumerable<VoiceLane> lanes)
    {
        string[] names = [.. lanes.Select(l => l.Name)];
        string more = names.Length > MostInTip ? $" and {names.Length - MostInTip} more" : "";
        return names.Length == 0 ? "" : $"\n{title}: {string.Join(", ", names.Take(MostInTip))}{more}";
    }

    private IEnumerable<ChapterViewModel> ChaptersBetween(GraphRowViewModel one, GraphRowViewModel other)
    {
        int[] ends = [.. Enumerable.Range(0, Rows.Count).Where(i => Rows[i] == one || Rows[i] == other)];
        return ends.Length == 0 ? [] : Rows.Skip(ends[0]).Take(ends[^1] - ends[0] + 1).SelectMany(r => r.Covered);
    }
}
