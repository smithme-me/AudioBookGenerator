namespace AudioBookGenerator.Data.Library;

/// <summary>
/// The samples, the scripts and the finished audio are in the project. The spoken lines are gigabytes that the app can make
/// again, so they are in the data folder of the app and not in the documents of the user.
/// </summary>
internal sealed class FileAudioStore(Folders folders, string linesFolder) : IAudioStore
{
    /// <summary>WAV is the first: the other file is not complete while it is there.</summary>
    private static readonly AudioFormat[] s_formats = Enum.GetValues<AudioFormat>();

    public string TakeFile(string project, string characterId, string takeId) =>
        Path.Combine(folders.Character(project, characterId), "Voices", FileNames.Check(takeId) + ".wav");

    public byte[] ReadTake(string project, string characterId, string takeId) =>
        FileGuard.Run("The voice sample could not be read", () => File.ReadAllBytes(TakeFile(project, characterId, takeId)));

    public void SaveTake(string project, string characterId, string takeId, byte[] wav) =>
        FileGuard.Run("The voice sample could not be saved", () => Write(TakeFile(project, characterId, takeId), wav));

    public void DeleteTake(string project, string characterId, string takeId) =>
        FileGuard.Run("The voice sample could not be deleted", () => File.Delete(TakeFile(project, characterId, takeId)));

    public ChapterScript? GetScript(string project, ChapterRef chapter) => FileGuard.Run("The script could not be read", () =>
    {
        string file = ScriptFile(project, chapter);
        return File.Exists(file) ? JsonFile.Read(file, JsonFile.Types.ChapterScript) : null;
    });

    public void SaveScript(string project, ChapterRef chapter, ChapterScript script) =>
        FileGuard.Run("The script could not be saved", () => JsonFile.Write(ScriptFile(project, chapter), script, JsonFile.Types.ChapterScript));

    public byte[]? GetLine(string project, ChapterRef chapter, string lineId) => FileGuard.Run("A spoken line could not be read", () =>
    {
        string file = LineFile(project, chapter, lineId);
        return File.Exists(file) ? File.ReadAllBytes(file) : null;
    });

    public void SaveLine(string project, ChapterRef chapter, string lineId, byte[] wav) =>
        FileGuard.Run("A spoken line could not be saved", () => Write(LineFile(project, chapter, lineId), wav));

    public void DeleteOtherLines(string project, ChapterRef chapter, IReadOnlySet<string> lineIds) =>
        FileGuard.Run("The old spoken lines could not be deleted", () =>
        {
            foreach (string file in FilesIn(LinesOf(project, chapter)).Where(f => !lineIds.Contains(Path.GetFileNameWithoutExtension(f))))
            {
                File.Delete(file);
            }
        });

    public string? FindAudio(string project, ChapterRef chapter) => FileGuard.Run("The audio could not be read", () =>
        s_formats.Select(f => PathOf(project, chapter, f)).FirstOrDefault(File.Exists));

    public string AudioFile(string project, ChapterRef chapter, AudioFormat format) => FileGuard.Run("The audio could not be saved", () =>
    {
        string file = PathOf(project, chapter, format);
        Directory.CreateDirectory(AudioFolder(project, chapter));
        return file;
    });

    public string SaveAudio(string project, ChapterRef chapter, byte[] wav) => FileGuard.Run("The audio could not be saved", () =>
    {
        string file = PathOf(project, chapter, AudioFormat.Wav);
        Write(file, wav);
        foreach (AudioFormat other in s_formats.Where(f => f != AudioFormat.Wav))
        {
            File.Delete(PathOf(project, chapter, other));
        }

        return file;
    });

    public void DeleteWav(string project, ChapterRef chapter, AudioFormat format) => FileGuard.Run("The audio could not be saved", () =>
    {
        if (format != AudioFormat.Wav && File.Exists(PathOf(project, chapter, format)))
        {
            File.Delete(PathOf(project, chapter, AudioFormat.Wav));
        }
    });

    public void DeleteLines(string project, Book? book) => FileGuard.Run("The old spoken lines could not be deleted", () =>
    {
        string folder = Path.Combine(linesFolder, FileNames.Check(project), book is null ? "" : FileNames.Check(book.Title));
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    });

    private string AudioFolder(string project, ChapterRef chapter) => Path.Combine(folders.Book(project, chapter.Book), "Audio");

    private string PathOf(string project, ChapterRef chapter, AudioFormat format) =>
        Path.Combine(AudioFolder(project, chapter), $"{folders.ChapterName(project, chapter)}.{format.ToString().ToLowerInvariant()}");

    private string ScriptFile(string project, ChapterRef chapter) =>
        Path.Combine(folders.Book(project, chapter.Book), "Scripts", folders.ChapterName(project, chapter) + ".json");

    private string LinesOf(string project, ChapterRef chapter) =>
        Path.Combine(linesFolder, FileNames.Check(project), FileNames.Check(chapter.Book), folders.ChapterName(project, chapter));

    private string LineFile(string project, ChapterRef chapter, string lineId) =>
        Path.Combine(LinesOf(project, chapter), FileNames.Check(lineId) + ".wav");

    private static string[] FilesIn(string folder) => Directory.Exists(folder) ? Directory.GetFiles(folder, "*.wav") : [];

    /// <summary>A file that is not complete never gets the name.</summary>
    private static void Write(string file, byte[] content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file) ?? "");
        File.WriteAllBytes(file + ".tmp", content);
        File.Move(file + ".tmp", file, overwrite: true);
    }
}
