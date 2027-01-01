using System.Globalization;
using AudioBookGenerator.Data.Library;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Data.Recordings;

/// <param name="programs">Runs ffmpeg, which the user installs.</param>
/// <param name="workFolder">For the converted file until the app has read it.</param>
internal sealed class RecordingReader(IPrograms programs, string workFolder) : IRecordingReader
{
    /// <summary>About 10 minutes of the quality of a CD. Without ffmpeg, the whole file goes into memory.</summary>
    public const long LargestWav = 128 * 1024 * 1024;

    private const string Message = "The recording could not be read";

    public IReadOnlyList<string> Extensions { get; } = ["mp3", "wav", "m4a", "aac", "flac", "ogg", "opus", "wma"];

    public async Task<byte[]> ReadAsync(string path, int rate, TimeSpan longest, CancellationToken cancellationToken)
    {
        string type = Path.GetExtension(path).TrimStart('.');
        if (!Extensions.Contains(type, StringComparer.OrdinalIgnoreCase))
        {
            throw Problem("The app reads MP3, WAV, M4A, AAC, FLAC, OGG, OPUS and WMA recordings.");
        }

        string file = Path.Combine(workFolder, Guid.NewGuid().ToString("N") + ".wav");
        FileGuard.Run(Message, () => Directory.CreateDirectory(workFolder));
        try
        {
            ProgramResult result = await programs.RunAsync("ffmpeg", Arguments(path, rate, longest, file), cancellationToken);
            return result.ExitCode switch
            {
                0 => await FileGuard.RunAsync(Message, () => File.ReadAllBytesAsync(file, cancellationToken)),
                ProgramResult.NotFound => await ReadWavAsync(path, type, cancellationToken),
                _ => throw Problem($"{Message}: ffmpeg found no sound in it that it knows."),
            };
        }
        finally
        {
            FileGuard.Run(Message, () => File.Delete(file));
        }
    }

    // A file can be a playlist in disguise, and its addresses must not reach the network.
    private static string[] Arguments(string path, int rate, TimeSpan longest, string file) =>
    [
        "-y", "-loglevel", "error", "-protocol_whitelist", "file", "-i", path,
        "-map", "0:a:0", "-t", longest.TotalSeconds.ToString(CultureInfo.InvariantCulture),
        "-ac", "1", "-ar", rate.ToString(CultureInfo.InvariantCulture), "-codec:a", "pcm_s16le", file,
    ];

    private static async Task<byte[]> ReadWavAsync(string path, string type, CancellationToken cancellationToken)
    {
        if (!type.Equals("wav", StringComparison.OrdinalIgnoreCase))
        {
            throw Problem($"The program ffmpeg is not installed, and {type.ToUpperInvariant()} files need it. Install it, or import a WAV file.");
        }

        return FileGuard.Run(Message, () => new FileInfo(path).Length) <= LargestWav
            ? await FileGuard.RunAsync(Message, () => File.ReadAllBytesAsync(path, cancellationToken))
            : throw Problem("The recording is too large.");
    }

    private static DataException Problem(string message) => new(message, innerException: null);
}
