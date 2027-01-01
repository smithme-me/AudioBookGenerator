using AudioBookGenerator.Data;

namespace AudioBookGenerator.Tests;

/// <summary>Gives the same sound for each path.</summary>
internal sealed class FakeRecordingReader : IRecordingReader
{
    /// <summary>A WAV file of 4 seconds.</summary>
    public byte[] Sound { get; set; } = FakeSpeechModel.Say("one two three four five six seven eight nine ten");

    public DataException? Error { get; set; }

    public List<string> Paths { get; } = [];

    public IReadOnlyList<string> Extensions { get; } = ["mp3", "wav"];

    public Task<byte[]> ReadAsync(string path, int rate, TimeSpan longest, CancellationToken cancellationToken)
    {
        Paths.Add(path);
        return Error is null ? Task.FromResult(Sound) : Task.FromException<byte[]>(Error);
    }
}
