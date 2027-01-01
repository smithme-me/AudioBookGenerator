using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>Which speech model does what.</summary>
public static class SpeechModels
{
    public static string NameOf(SpeechKind kind) => kind == SpeechKind.Design ? "VoiceDesign" : "Base";

    /// <summary>For a message.</summary>
    public static string JobOf(SpeechKind kind) =>
        kind == SpeechKind.Design ? "make a voice from a description" : "copy the voice of a sample";

    /// <summary>Most models have only the voices of their maker, and those are of no use here.</summary>
    public static bool CanUse(SpeechEndpoint endpoint, SpeechKind kind) =>
        endpoint.Provider == ModelProvider.Vllm ? Is(endpoint.Model, kind) : endpoint.IsPromptDriven;

    /// <summary>For Qwen3-TTS: the end of the name tells it.</summary>
    public static bool Is(string? model, SpeechKind kind) => model?.EndsWith(NameOf(kind), StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>The servers of the list that have a model of this kind.</summary>
    public static IEnumerable<ListedServer> Of(IEnumerable<ListedServer> servers, SpeechKind kind) => servers.Where(s => Is(s.Model, kind));
}
