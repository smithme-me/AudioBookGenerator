namespace AudioBookGenerator.Data.Models;

/// <summary>For the command <c>request</c> of <c>ait-cli-llm</c>. A prompt of the user has no instructions and no schema.</summary>
internal sealed record TextRequest(
    string Provider,
    string? Host,
    string? KeyName,
    string Model,
    string? Effort,
    string? Instructions,
    string Prompt,
    TextRequest.Shape? Schema,
    int? SchemaRetries)
{
    internal sealed record Shape(
        string Type,
        IReadOnlyDictionary<string, Shape>? Properties,
        IReadOnlyList<string>? Required,
        bool? AdditionalProperties,
        Shape? Items,
        IReadOnlyList<string>? Enum)
    {
        public static Shape From(JsonShape shape) => new(
            shape.Type,
            shape.Properties?.ToDictionary(p => p.Key, p => From(p.Value), StringComparer.Ordinal),
            shape.Properties is null ? null : [.. shape.Properties.Keys],
            shape.Properties is null ? null : false,
            shape.Items is null ? null : From(shape.Items),
            shape.Enum);
    }
}
