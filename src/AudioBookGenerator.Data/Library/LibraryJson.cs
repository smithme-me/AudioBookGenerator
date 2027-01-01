using System.Text.Json.Serialization;

namespace AudioBookGenerator.Data.Library;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(Character))]
[JsonSerializable(typeof(StoryTimeline))]
[JsonSerializable(typeof(PassageNotes))]
[JsonSerializable(typeof(BookCast))]
[JsonSerializable(typeof(ChapterScript))]
[JsonSerializable(typeof(IReadOnlyList<Rephrase>))]
internal sealed partial class LibraryJson : JsonSerializerContext;
