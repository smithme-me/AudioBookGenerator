namespace AudioBookGenerator.Core.Settings;

/// <summary>The per-user folders of the app.</summary>
public static class AppPaths
{
    public static string DataDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AudioBookGenerator");

    public static string SettingsFile { get; } = Path.Combine(DataDirectory, "settings.json");

    /// <summary>The first library folder. It is with the documents of the user, because the user opens and changes the files in it.</summary>
    public static string DefaultLibrary { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Audio Book Generator");

    /// <summary>The spoken lines of the audiobooks, which are too large for a folder that a cloud drive copies.</summary>
    public static string SpeechDirectory { get; } = Path.Combine(DataDirectory, "Speech");

    public static string LogsDirectory { get; } = Path.Combine(DataDirectory, "Logs");
}
