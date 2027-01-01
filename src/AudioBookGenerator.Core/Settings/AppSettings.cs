using System.Text.Json.Serialization;
using AudioBookGenerator.Core.Voices;

namespace AudioBookGenerator.Core.Settings;

public sealed record AppSettings
{
    // Not init: the JSON source generator gives an init property that the file does not have 0 or null, not its initial value.
    public AppTheme Theme { get; set; } = AppTheme.System;

    /// <summary>The see-through part of the window, in percent.</summary>
    public int Transparency { get; set; } = 25;

    /// <summary>A <c>#RRGGBB</c> color in place of the OS accent color; null uses the OS color.</summary>
    public string? AccentColor { get; set; }

    /// <summary>The folder with the projects; null uses <see cref="AppPaths.DefaultLibrary"/>.</summary>
    public string? LibraryFolder { get; set; }

    /// <summary>The id of a <see cref="Data.ModelProvider"/>.</summary>
    public string ModelProvider { get; set; } = Data.ModelProvider.Ollama;

    /// <summary>The address of the Ollama server. The default is one on this computer.</summary>
    public string ModelAddress { get; set; } = "http://localhost:11434";

    /// <summary>Empty until the user picks a model.</summary>
    public string ModelName { get; set; } = "";

    /// <summary>The last model of each other provider, by its id, so that a change of the provider loses no choice.</summary>
    public IReadOnlyDictionary<string, string>? OtherModels { get; set; }

    /// <summary>For the text model: see <see cref="Settings.KeyNames"/>.</summary>
    public IReadOnlyDictionary<string, string>? KeyNames { get; set; }

    /// <summary>Makes the voices.</summary>
    public SpeechServer DesignServer { get; set; } = new();

    /// <summary>Speaks the book.</summary>
    public SpeechServer CloneServer { get; set; } = new();

    /// <summary>All except WAV need ffmpeg.</summary>
    public Data.AudioFormat AudioFormat { get; set; } = Data.AudioFormat.Wav;

    /// <summary>The project that opens at the start.</summary>
    public string? LastProject { get; set; }

    [JsonIgnore]
    public string Library => string.IsNullOrWhiteSpace(LibraryFolder) ? AppPaths.DefaultLibrary : LibraryFolder;
}
