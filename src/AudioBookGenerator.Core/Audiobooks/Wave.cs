using System.Buffers.Binary;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Sound with one channel of 16 bits.</summary>
public sealed record Wave(int Rate, short[] Samples)
{
    /// <summary>The rate of Qwen3-TTS.</summary>
    public const int SpeechRate = 24_000;

    private const int HeaderLength = 44;
    private const int ChunkHeaderLength = 8;

    /// <summary>Quieter than this is silence.</summary>
    private const int Silence = 330;

    /// <summary>The level that audiobooks have, as a part of the loudest possible sound: -20 dB.</summary>
    private const double Level = 0.1;

    private const double HighestPeak = 0.9;
    private const double MostGain = 4;

    public TimeSpan Length => TimeSpan.FromSeconds((double)Samples.Length / Rate);

    /// <summary>Two channels become one.</summary>
    /// <exception cref="DataException">The bytes are not a WAV file of 16 bits with one or two channels.</exception>
    public static Wave Read(byte[] file)
    {
        ReadOnlySpan<byte> bytes = file;
        int rate = 0;
        int channels = 0;
        if (bytes.Length > ChunkHeaderLength + 4 && bytes[..4].SequenceEqual("RIFF"u8))
        {
            int position = ChunkHeaderLength + 4;
            while (position + ChunkHeaderLength <= bytes.Length)
            {
                ReadOnlySpan<byte> name = bytes.Slice(position, 4);
                uint size = BinaryPrimitives.ReadUInt32LittleEndian(bytes[(position + 4)..]);
                position += ChunkHeaderLength;

                // A server that streams does not know the size, and writes the largest number.
                int length = (int)Math.Min(size, (uint)(bytes.Length - position));
                ReadOnlySpan<byte> chunk = bytes.Slice(position, length);
                if (name.SequenceEqual("fmt "u8) && length >= 16 && IsSupported(chunk))
                {
                    rate = BinaryPrimitives.ReadInt32LittleEndian(chunk[4..]);
                    channels = BinaryPrimitives.ReadInt16LittleEndian(chunk[2..]);
                }
                else if (name.SequenceEqual("data"u8) && rate > 0)
                {
                    return new Wave(rate, SamplesOf(chunk, channels));
                }

                position += length + (length % 2);
            }
        }

        throw new DataException("The sound is not a WAV file of 16 bits with 1 or 2 channels.", innerException: null);
    }

    public byte[] ToFile()
    {
        byte[] file = new byte[HeaderLength + (Samples.Length * 2)];
        Span<byte> bytes = file;
        "RIFF"u8.CopyTo(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[4..], file.Length - ChunkHeaderLength);
        "WAVEfmt "u8.CopyTo(bytes[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(bytes[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(bytes[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[24..], Rate);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[28..], Rate * 2);
        BinaryPrimitives.WriteInt16LittleEndian(bytes[32..], 2);
        BinaryPrimitives.WriteInt16LittleEndian(bytes[34..], 16);
        "data"u8.CopyTo(bytes[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[40..], Samples.Length * 2);
        for (int i = 0; i < Samples.Length; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(bytes[(HeaderLength + (i * 2))..], Samples[i]);
        }

        return file;
    }

    /// <summary>Without the silence at both ends, and as loud as the other voices.</summary>
    /// <param name="volume">Percent of the level that audiobooks have.</param>
    public Wave Polish(int volume)
    {
        int first = Array.FindIndex(Samples, IsLoud);
        if (first < 0)
        {
            return this with { Samples = [] };
        }

        // A soft start or end of a word is below the limit.
        int margin = Rate / 20;
        int start = Math.Max(0, first - margin);
        int end = Math.Min(Samples.Length, Array.FindLastIndex(Samples, IsLoud) + margin);
        short[] sound = Samples[start..end];
        double[] loud = [.. sound.Where(IsLoud).Select(s => s / (double)short.MaxValue)];
        double gain = Math.Min(MostGain, Level * volume / 100 / Math.Sqrt(loud.Average(s => s * s)));
        gain = Math.Min(gain, HighestPeak / loud.Max(Math.Abs));
        return this with { Samples = [.. sound.Select(s => (short)(s * gain))] };
    }

    /// <param name="pace">Percent of the speed. The pitch stays.</param>
    public Wave AtPace(int pace) => this with { Samples = TimeStretch.Apply(Samples, Rate, pace) };

    public Wave AtRate(int rate) => rate == Rate ? this : new Wave(rate, Resampler.Apply(Samples, Rate, rate));

    /// <summary>Each sound with the pause that follows it.</summary>
    /// <exception cref="DataException">The sounds have different rates.</exception>
    public static Wave Join(IReadOnlyList<(Wave Sound, TimeSpan Pause)> parts)
    {
        int rate = parts[0].Sound.Rate;
        if (parts.Any(p => p.Sound.Rate != rate))
        {
            throw new DataException("The spoken lines have different sample rates.", innerException: null);
        }

        int[] lengths = [.. parts.Select(p => p.Sound.Samples.Length + (int)(p.Pause.TotalSeconds * rate))];
        short[] samples = new short[lengths.Sum()];
        int position = 0;
        for (int i = 0; i < parts.Count; i++)
        {
            parts[i].Sound.Samples.CopyTo(samples, position);
            position += lengths[i];
        }

        return new Wave(rate, samples);
    }

    private static bool IsLoud(short sample) => sample is > Silence or < -Silence;

    /// <summary>PCM, 16 bits.</summary>
    private static bool IsSupported(ReadOnlySpan<byte> format)
    {
        short kind = BinaryPrimitives.ReadInt16LittleEndian(format);
        short channels = BinaryPrimitives.ReadInt16LittleEndian(format[2..]);
        short bits = BinaryPrimitives.ReadInt16LittleEndian(format[14..]);
        return channels is 1 or 2 && (kind, bits) == (1, 16);
    }

    private static short[] SamplesOf(ReadOnlySpan<byte> data, int channels)
    {
        short[] samples = new short[data.Length / 2 / channels];
        for (int i = 0; i < samples.Length; i++)
        {
            int sum = 0;
            for (int channel = 0; channel < channels; channel++)
            {
                sum += BinaryPrimitives.ReadInt16LittleEndian(data[(((i * channels) + channel) * 2)..]);
            }

            samples[i] = (short)(sum / channels);
        }

        return samples;
    }
}
