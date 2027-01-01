using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>An audio file of the user, from which a part becomes a voice sample.</summary>
public sealed class Recording
{
    /// <summary>In a longer one, a part of some seconds is hard to find.</summary>
    public static readonly TimeSpan Longest = TimeSpan.FromMinutes(10);

    private const int PeaksInSecond = 100;

    /// <summary>A part of the loudest sound.</summary>
    private const float Silence = 0.05f;

    private const double FirstLength = 15;

    private readonly Wave _wave;

    private Recording(Wave wave, bool isCut)
    {
        _wave = wave;
        IsCut = isCut;
        Peaks = PeaksOf(wave);
        FirstRange = Choose(wave.Length.TotalSeconds, Peaks);
    }

    /// <summary>True when the file goes on after <see cref="Longest"/>.</summary>
    public bool IsCut { get; }

    /// <summary>The level of each small part, from 0 to 1 for the loudest one.</summary>
    public IReadOnlyList<float> Peaks { get; }

    /// <summary>All of a short recording, or else a part from the first sound.</summary>
    public SampleRange FirstRange { get; }

    /// <exception cref="DataException">The file is no WAV file, or is too short or silent.</exception>
    public static Recording Read(byte[] file)
    {
        var wave = Wave.Read(file);
        if (wave.Length.TotalSeconds < SampleRange.Shortest)
        {
            throw TooShort("The recording");
        }

        long most = (long)Longest.TotalSeconds * wave.Rate;
        bool isCut = wave.Samples.Length > most;
        var recording = new Recording(isCut ? wave with { Samples = wave.Samples[..(int)most] } : wave, isCut);
        return recording.Peaks.Any(p => p > 0) ? recording : throw new DataException("The recording is silent.", innerException: null);
    }

    /// <summary>The part as it is, to hear it.</summary>
    /// <returns>A WAV file.</returns>
    public byte[] Cut(SampleRange range) => PartOf(range).ToFile();

    /// <summary>The part without the silence at its ends, for the speech model.</summary>
    /// <returns>A WAV file.</returns>
    /// <exception cref="DataException">The part is almost silent.</exception>
    public byte[] ToSample(SampleRange range)
    {
        Wave speech = PartOf(range).Polish(volume: 100);

        // Less than the limit of the range: a part of 3 seconds can have a short pause at an end.
        return speech.Length.TotalSeconds >= SampleRange.Shortest - 1
            ? speech.AtRate(Wave.SpeechRate).ToFile()
            : throw TooShort("The part without its silence");
    }

    private static DataException TooShort(string what) =>
        new($"{what} is too short to copy a voice. Use at least {SampleRange.Shortest} seconds of speech.", innerException: null);

    private Wave PartOf(SampleRange range)
    {
        int start = Math.Clamp((int)(range.Start * _wave.Rate), 0, _wave.Samples.Length);
        int end = Math.Clamp((int)(range.End * _wave.Rate), start, _wave.Samples.Length);
        return _wave with { Samples = _wave.Samples[start..end] };
    }

    private static float[] PeaksOf(Wave wave)
    {
        int size = Math.Max(1, wave.Rate / PeaksInSecond);
        float[] peaks = [.. wave.Samples.Chunk(size).Select(c => (float)c.Max(s => Math.Abs((int)s)))];
        float loudest = Math.Max(1, peaks.Max());
        return [.. peaks.Select(p => p / loudest)];
    }

    private static SampleRange Choose(double length, IReadOnlyList<float> peaks)
    {
        var all = new SampleRange(length, 0, length);
        if (length <= SampleRange.Longest)
        {
            return all;
        }

        double first = length * peaks.TakeWhile(p => p < Silence).Count() / peaks.Count;
        return new SampleRange(length, 0, FirstLength).MovedTo(first - 0.1);
    }
}
