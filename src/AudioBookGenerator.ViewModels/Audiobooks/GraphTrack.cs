namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>What a row of the graph draws: the lines of the speakers, and on them the path of the narration.</summary>
/// <param name="Lanes">The speakers of the lines, from the left.</param>
/// <param name="Marks">The lines that the row has.</param>
/// <param name="Lane">Where the path is in this row; null before the first chapter, and where the narrator is hidden.</param>
/// <param name="Above">Where the path is in the row above; null at its start.</param>
/// <param name="Below">Where the path is in the row below; null at its end, and before its start.</param>
/// <param name="IsChapter">False for the title of a book, which has no point.</param>
public sealed record GraphTrack(
    IReadOnlyList<LaneViewModel> Lanes, IReadOnlyList<LaneMark> Marks, int? Lane, int? Above, int? Below, bool IsChapter)
{
    /// <summary>One track for each row.</summary>
    /// <param name="rows">The rows that show.</param>
    /// <param name="lanes">The speakers that are shown. The line of the standard narrator, with the number 0, never ends.</param>
    /// <param name="found">For each line, the rows with its speaker.</param>
    internal static IReadOnlyList<GraphTrack> Of(
        IReadOnlyList<GraphPlace> rows, IReadOnlyList<LaneViewModel> lanes, IReadOnlyList<IReadOnlySet<int>> found)
    {
        int?[] path = new int?[rows.Count];
        for (int row = 0; row < path.Length; row++)
        {
            int? before = row > 0 ? path[row - 1] : null;
            path[row] = rows[row].HasChapters ? rows[row].Teller : before;
        }

        int first = rows.TakeWhile(r => !r.HasChapters).Count();
        (int First, int Last)[] spans = [.. lanes.Select((lane, l) => lane.Number == 0 ? (first, path.Length - 1) : SpanOf(found[l]))];

        return
        [
            .. path.Select((lane, row) => new GraphTrack(
                lanes,
                [.. spans.Select((s, l) => new LaneMark(l, s.First < row && row <= s.Last, s.First <= row && row < s.Last, found[l].Contains(row)))],
                lane,
                row > 0 ? path[row - 1] : null,
                lane is not null && row + 1 < path.Length ? path[row + 1] : null,
                rows[row].IsChapter)),
        ];
    }

    private static (int First, int Last) SpanOf(IReadOnlySet<int> rows) =>
        rows.Count == 0 ? (int.MaxValue, int.MinValue) : (rows.Min(), rows.Max());
}
