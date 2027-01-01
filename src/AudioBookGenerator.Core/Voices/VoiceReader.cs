using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>Says a piece of text in the voice of a sample, at the normal pace.</summary>
internal sealed class VoiceReader(ISpeechModel model)
{
    /// <summary>The model sometimes stops too early or goes on without words. A second try is almost always right.</summary>
    /// <returns>A WAV file.</returns>
    public async Task<byte[]> SayAsync(
        SpeechEndpoint server, VoiceClip voice, VoiceSettings settings, string text, CancellationToken cancellationToken)
    {
        byte[] sound = Fit(server, await model.SpeakAsync(server, voice, settings, text, cancellationToken));
        return IsPlausible(text, Wave.Read(sound).Polish(settings.Volume).Length)
            ? sound
            : Fit(server, await model.SpeakAsync(server, voice, settings, text, cancellationToken));
    }

    /// <summary>A chapter can have lines of both kinds of server, and they must have the same rate.</summary>
    public static byte[] Fit(SpeechEndpoint server, byte[] sound) =>
        server.IsRemote ? Wave.Read(sound).AtRate(Wave.SpeechRate).ToFile() : sound;

    private static bool IsPlausible(string text, TimeSpan length)
    {
        int words = Prose.CountWords(text);
        return length.TotalSeconds > words * 0.12 && length.TotalSeconds < (words * 0.9) + 3;
    }
}
