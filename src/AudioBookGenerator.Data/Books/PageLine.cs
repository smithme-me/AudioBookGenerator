namespace AudioBookGenerator.Data.Books;

/// <summary>A printed line. The positions are from the left and the bottom of the page, in any unit.</summary>
internal sealed record PageLine(string Text, double Left, double Right, double Baseline, double Size)
{
    /// <summary>The width of the first word and of the space before it.</summary>
    public required double FirstWord { get; init; }

    /// <summary>True for a space after the last word. A word processor puts it where it wraps a paragraph.</summary>
    public required bool HasSpace { get; init; }

    public PageLine Scale(double unit) => this with
    {
        Left = Left / unit,
        Right = Right / unit,
        Baseline = Baseline / unit,
        Size = Size / unit,
        FirstWord = FirstWord / unit,
    };
}
