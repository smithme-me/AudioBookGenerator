using System.Text.Json.Serialization;
using AudioBookGenerator.Data.Models;
using AudioBookGenerator.Data.Servers;
using AudioBookGenerator.Data.Speech;

namespace AudioBookGenerator.Data.Tools;

/// <summary>What goes to the tools and comes back from them.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ModelList))]
[JsonSerializable(typeof(TextRequest))]
[JsonSerializable(typeof(TextAnswer))]
[JsonSerializable(typeof(SpeechRequest))]
[JsonSerializable(typeof(ServerList))]
[JsonSerializable(typeof(StartResult))]
[JsonSerializable(typeof(TrayResult))]
internal sealed partial class ToolJson : JsonSerializerContext;
