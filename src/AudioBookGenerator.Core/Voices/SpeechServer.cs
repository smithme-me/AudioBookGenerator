using System.Text.Json.Serialization;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>The choice of the user for one of the two speech models.</summary>
public sealed record SpeechServer
{
    // Not init: the JSON source generator gives an init property that the file does not have 0 or null, not its initial value.

    /// <summary>The id of a <see cref="ModelProvider"/>.</summary>
    public string Provider { get; set; } = ModelProvider.Vllm;

    /// <summary>TTS Server Manager runs the server, if it can: see <see cref="UsesManager"/>.</summary>
    public bool IsManaged { get; set; } = true;

    /// <summary>The name in the list of TTS Server Manager. Empty for one with the right model.</summary>
    public string Name { get; set; } = "";

    /// <summary>Of a server that the user runs.</summary>
    public string Address { get; set; } = "";

    /// <summary>Not for a server of TTS Server Manager: its list has the model.</summary>
    public string Model { get; set; } = "";

    /// <summary>Of each provider, so that a change of the provider never sends the wrong key.</summary>
    public IReadOnlyDictionary<string, string>? KeyNames { get; set; }

    [JsonIgnore]
    public string KeyName => Settings.KeyNames.Of(KeyNames, Provider);

    /// <summary>TTS Server Manager has only vLLM-Omni servers.</summary>
    [JsonIgnore]
    public bool CanBeManaged => Provider == ModelProvider.Vllm;

    [JsonIgnore]
    public bool UsesManager => IsManaged && CanBeManaged;
}
