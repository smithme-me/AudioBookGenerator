using System.Text.Json.Serialization;

namespace AudioBookGenerator.Data.Speech;

/// <summary>For the command <c>request</c> of <c>ait-cli-tts</c>.</summary>
internal sealed record SpeechRequest(
    string Provider,
    string? Host,
    string? KeyName,
    string Model,
    string Input,
    string Format,
    string? Language,
    string? Instructions,
    [property: JsonPropertyName("params")] SpeechRequest.ModelFields? Fields)
{
    /// <summary>The fields that only one model has. The tool sends them to the server as they are.</summary>
    internal sealed record ModelFields
    {
        [JsonPropertyName("task_type")]
        public string? TaskType { get; init; }

        [JsonPropertyName("seed")]
        public int? Seed { get; init; }

        [JsonPropertyName("ref_audio")]
        public string? RefAudio { get; init; }

        [JsonPropertyName("ref_text")]
        public string? RefText { get; init; }

        [JsonPropertyName("x_vector_only_mode")]
        public bool? XVectorOnlyMode { get; init; }

        /// <summary>The voice samples, for a prompt-driven model.</summary>
        [JsonPropertyName("input_references")]
        public IReadOnlyList<Reference>? References { get; init; }
    }

    internal sealed record Reference(
        [property: JsonPropertyName("type")] string Type, [property: JsonPropertyName("input_audio")] AudioData Audio);

    internal sealed record AudioData([property: JsonPropertyName("data")] string Data);
}
