using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>Most graphics cards have no room for a text model beside a speech model.</summary>
public static class GraphicsCard
{
    /// <summary>True when the app can take the text model and the speech servers off the card of this computer.</summary>
    public static bool CanShare(ModelServer text, SpeechServers speech)
    {
        bool startsServers = speech.DesignServer.UsesManager || speech.CloneServer.UsesManager;
        return startsServers && HasLocalOllama(text.Provider, text.Address) && !IsInCloud(text.Model);
    }

    /// <summary>With an address, the command of Ollama can control another server than the one that answers.</summary>
    public static bool HasLocalOllama(string provider, string address) => provider == ModelProvider.Ollama && string.IsNullOrWhiteSpace(address);

    /// <summary>Ollama sends the questions for a model such as <c>glm-5.2:cloud</c> or <c>gpt-oss:120b-cloud</c> to the internet.</summary>
    private static bool IsInCloud(string model) =>
        model.Contains(':', StringComparison.Ordinal) && model.EndsWith("cloud", StringComparison.OrdinalIgnoreCase);
}
