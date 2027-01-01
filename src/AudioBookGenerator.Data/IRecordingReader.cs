namespace AudioBookGenerator.Data;

/// <summary>Reads an audio file of the user.</summary>
public interface IRecordingReader
{
    /// <summary>The file types that it reads, such as <c>mp3</c>. All except <c>wav</c> need ffmpeg.</summary>
    IReadOnlyList<string> Extensions { get; }

    /// <param name="path">The file.</param>
    /// <param name="rate">The samples of each second.</param>
    /// <param name="longest">The reader can leave out what comes after this.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>A WAV file. Without ffmpeg it is the file of the user, with its own rate and format.</returns>
    /// <exception cref="DataException">The file cannot be read, or has no sound.</exception>
    Task<byte[]> ReadAsync(string path, int rate, TimeSpan longest, CancellationToken cancellationToken);
}
