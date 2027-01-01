namespace AudioBookGenerator.Data;

/// <summary>The recordings of a project. Each method throws <see cref="DataException"/> when a file cannot be read or written.</summary>
public interface IAudioStore
{
    /// <summary>The WAV file of a <see cref="VoiceTake"/>, to play it.</summary>
    string TakeFile(string project, string characterId, string takeId);

    byte[] ReadTake(string project, string characterId, string takeId);

    void SaveTake(string project, string characterId, string takeId, byte[] wav);

    void DeleteTake(string project, string characterId, string takeId);

    /// <summary>Null when the user has no script for this chapter yet.</summary>
    ChapterScript? GetScript(string project, ChapterRef chapter);

    void SaveScript(string project, ChapterRef chapter, ChapterScript script);

    /// <summary>One spoken line, which stays until the chapter is made without it. Null when it is not there.</summary>
    byte[]? GetLine(string project, ChapterRef chapter, string lineId);

    void SaveLine(string project, ChapterRef chapter, string lineId, byte[] wav);

    void DeleteOtherLines(string project, ChapterRef chapter, IReadOnlySet<string> lineIds);

    /// <summary>Of a book, or without a book of the whole project.</summary>
    void DeleteLines(string project, Book? book);

    /// <summary>The finished audio of a chapter; null when there is none.</summary>
    string? FindAudio(string project, ChapterRef chapter);

    /// <summary>The place for the audio of a chapter, in a folder that exists.</summary>
    /// <param name="project">The project.</param>
    /// <param name="chapter">The chapter.</param>
    /// <param name="format">The type, which gives the extension.</param>
    string AudioFile(string project, ChapterRef chapter, AudioFormat format);

    /// <summary>Replaces the audio of the chapter, of each type, with this WAV file.</summary>
    string SaveAudio(string project, ChapterRef chapter, byte[] wav);

    /// <summary>For after the file of this type is complete: while there is a WAV file, that is the audio of the chapter.</summary>
    void DeleteWav(string project, ChapterRef chapter, AudioFormat format);
}
