using System.Text.Json.Serialization;
using AudioBookGenerator.Core.Casting;

namespace AudioBookGenerator.Core.Analysis;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PassageAnswer))]
[JsonSerializable(typeof(CharacterAnswer))]
[JsonSerializable(typeof(NamesAnswer))]
[JsonSerializable(typeof(PairsAnswer))]
[JsonSerializable(typeof(PersonasAnswer))]
[JsonSerializable(typeof(ProfileAnswer))]
[JsonSerializable(typeof(SpeakersAnswer))]
internal sealed partial class AnswerJson : JsonSerializerContext;
