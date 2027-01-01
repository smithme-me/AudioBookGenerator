namespace AudioBookGenerator.Core.Voices;

/// <summary>The part of a recording that becomes a voice sample, in seconds. Each change keeps it inside the limits.</summary>
public sealed record SampleRange(double Length, double Start, double End)
{
    /// <summary>The speech model needs about 3 seconds to copy a voice.</summary>
    public const double Shortest = 3;

    /// <summary>The sample goes out with each line of the book, and a long one makes the voice no better.</summary>
    public const double Longest = 30;

    /// <summary>At a limit, the end moves too.</summary>
    public SampleRange WithStart(double value)
    {
        double start = Math.Max(0, Math.Min(value, Length - Shortest));
        return this with { Start = start, End = Math.Min(Length, Math.Max(start + Shortest, Math.Min(End, start + Longest))) };
    }

    /// <summary>At a limit, the start moves too.</summary>
    public SampleRange WithEnd(double value)
    {
        double end = Math.Min(Length, Math.Max(value, Shortest));
        return this with { Start = Math.Max(0, Math.Max(end - Longest, Math.Min(Start, end - Shortest))), End = end };
    }

    public SampleRange MovedTo(double value)
    {
        double size = End - Start;
        double start = Math.Max(0, Math.Min(value, Length - size));
        return this with { Start = start, End = Math.Min(Length, start + size) };
    }
}
