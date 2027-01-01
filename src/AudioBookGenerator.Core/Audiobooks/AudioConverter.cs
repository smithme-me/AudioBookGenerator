using AudioBookGenerator.Data;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Makes the other types from a WAV file with ffmpeg, which the user installs.</summary>
public sealed class AudioConverter(IPrograms programs)
{
    private const string Program = "ffmpeg";

    public async Task<bool> IsInstalledAsync(CancellationToken cancellationToken)
    {
        ProgramResult result = await programs.RunAsync(Program, ["-version"], cancellationToken);
        return result.ExitCode != ProgramResult.NotFound;
    }

    /// <summary>False when ffmpeg cannot make the file: some builds of it leave out a codec.</summary>
    /// <param name="wav">The path of the sound.</param>
    /// <param name="file">The path of the new file, which is replaced.</param>
    /// <param name="format">The type of the new file.</param>
    /// <param name="tags">What a player shows, such as <c>title=Chapter 1</c>.</param>
    /// <param name="cancellationToken">Ends ffmpeg.</param>
    internal async Task<bool> ConvertAsync(
        string wav, string file, AudioFormat format, IReadOnlyList<string> tags, CancellationToken cancellationToken)
    {
        string[] arguments =
        [
            "-y", "-loglevel", "error", "-i", wav, .. CodecOf(format), .. tags.SelectMany(t => new[] { "-metadata", t }), file,
        ];

        ProgramResult result = await programs.RunAsync(Program, arguments, cancellationToken);
        return result.Succeeded;
    }

    private static string[] CodecOf(AudioFormat format) => format switch
    {
        AudioFormat.Mp3 => ["-codec:a", "libmp3lame", "-q:a", "3"],
        AudioFormat.M4a => ["-codec:a", "aac", "-b:a", "64k"],
        AudioFormat.Flac => ["-codec:a", "flac"],
        AudioFormat.Opus => ["-codec:a", "libopus", "-b:a", "48k"],
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "ffmpeg makes no file of this type for the app."),
    };
}
