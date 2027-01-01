namespace AudioBookGenerator.Data;

/// <summary>A question whose answer is JSON in the given shape.</summary>
public sealed record ModelQuestion(string Instructions, string Text, string ShapeName, JsonShape Shape)
{
    /// <summary>True to answer without reasoning, which takes a quarter of the time.</summary>
    public bool IsQuick { get; init; }
}
