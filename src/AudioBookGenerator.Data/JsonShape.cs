namespace AudioBookGenerator.Data;

/// <summary>The part of JSON Schema that a model's answer needs. Null members are not written.</summary>
public sealed record JsonShape(string Type)
{
    public static JsonShape Text { get; } = new("string");

    public static JsonShape Number { get; } = new("integer");

    public IReadOnlyDictionary<string, JsonShape>? Properties { get; private init; }

    public JsonShape? Items { get; private init; }

    public IReadOnlyList<string>? Enum { get; private init; }

    public static JsonShape OneOf(IReadOnlyList<string> values) => Text with { Enum = values };

    public static JsonShape ListOf(JsonShape items) => new("array") { Items = items };

    /// <summary>Every property is required, and no other is allowed.</summary>
    public static JsonShape ObjectWith(IReadOnlyDictionary<string, JsonShape> properties) => new("object") { Properties = properties };
}
