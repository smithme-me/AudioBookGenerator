namespace AudioBookGenerator.Data;

/// <summary>A question whose answer is JSON in the given shape.</summary>
public sealed record ModelQuestion(ModelJob Job, string Instructions, string Text, string ShapeName, JsonShape Shape);
