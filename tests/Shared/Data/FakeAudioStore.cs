using System.Collections.Concurrent;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Tests;

/// <summary>Recordings in memory. The name of the audio of a chapter ends with its type.</summary>
internal sealed class FakeAudioStore : IAudioStore
{
    private readonly Dictionary<ChapterRef, ChapterScript> _scripts = [];
    private readonly Dictionary<ChapterRef, AudioFormat> _types = [];

    public Dictionary<string, byte[]> Takes { get; } = new(StringComparer.Ordinal);

    public ConcurrentDictionary<string, byte[]> Lines { get; } = new(StringComparer.Ordinal);

    public Dictionary<ChapterRef, byte[]> Audio { get; } = [];

    public List<Book?> DeletedLines { get; } = [];

    public string TakeFile(string project, string characterId, string takeId) => $"{characterId}/{takeId}.wav";

    public byte[] ReadTake(string project, string characterId, string takeId) =>
        Takes.TryGetValue(takeId, out byte[]? wav) ? wav : throw new DataException("The voice sample could not be read.", innerException: null);

    public void SaveTake(string project, string characterId, string takeId, byte[] wav) => Takes[takeId] = wav;

    public void DeleteTake(string project, string characterId, string takeId) => Takes.Remove(takeId);

    public ChapterScript? GetScript(string project, ChapterRef chapter) => _scripts.GetValueOrDefault(chapter);

    public void SaveScript(string project, ChapterRef chapter, ChapterScript script) => _scripts[chapter] = script;

    public byte[]? GetLine(string project, ChapterRef chapter, string lineId) => Lines.GetValueOrDefault(lineId);

    public void SaveLine(string project, ChapterRef chapter, string lineId, byte[] wav) => Lines[lineId] = wav;

    public void DeleteOtherLines(string project, ChapterRef chapter, IReadOnlySet<string> lineIds)
    {
        foreach (string id in Lines.Keys.Where(id => !lineIds.Contains(id)))
        {
            Lines.TryRemove(id, out _);
        }
    }

    public void DeleteLines(string project, Book? book) => DeletedLines.Add(book);

    public string? FindAudio(string project, ChapterRef chapter) =>
        _types.TryGetValue(chapter, out AudioFormat type) ? AudioFile(project, chapter, type) : null;

    public string AudioFile(string project, ChapterRef chapter, AudioFormat format) =>
        $"{chapter.Book}/{chapter.Chapter}.{format.ToString().ToLowerInvariant()}";

    public string SaveAudio(string project, ChapterRef chapter, byte[] wav)
    {
        Audio[chapter] = wav;
        _types[chapter] = AudioFormat.Wav;
        return AudioFile(project, chapter, AudioFormat.Wav);
    }

    public void DeleteWav(string project, ChapterRef chapter, AudioFormat format) => _types[chapter] = format;
}
