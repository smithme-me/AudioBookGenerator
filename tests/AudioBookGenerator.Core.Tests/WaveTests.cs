using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Tests;

public sealed class WaveTests
{
    [Fact]
    public void A_file_reads_back_as_written()
    {
        var wave = new Wave(24000, [1, -2, short.MaxValue, short.MinValue]);

        var read = Wave.Read(wave.ToFile());

        Assert.Equal(24000, read.Rate);
        Assert.Equal(wave.Samples, read.Samples);
    }

    [Fact]
    public void A_stream_without_a_known_size_is_read_to_its_end()
    {
        byte[] file = new Wave(24000, [5, 6]).ToFile();
        file.AsSpan(40, 4).Fill(0xFF);

        Assert.Equal([5, 6], Wave.Read(file).Samples);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(20)]
    [InlineData(43)]
    public void A_damaged_file_is_refused(int length) =>
        Assert.Throws<DataException>(() => Wave.Read(new Wave(24000, [1, 2]).ToFile()[..length]));

    [Fact]
    public void Two_channels_become_one()
    {
        byte[] file = new Wave(24000, [100, 300, -32768, -32768, 7]).ToFile();
        file[22] = 2;

        Assert.Equal([200, -32768], Wave.Read(file).Samples);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(255)]
    public void Another_number_of_channels_is_refused(byte channels)
    {
        byte[] file = new Wave(24000, [1, 2]).ToFile();
        file[22] = channels;

        Assert.Throws<DataException>(() => Wave.Read(file));
    }

    [Theory]
    [InlineData(48000, 1000, 0.98, 1.02)]
    [InlineData(48000, 18000, 0, 0.01)]
    [InlineData(16000, 1000, 0.98, 1.02)]
    [InlineData(44100, 1000, 0.98, 1.02)]
    public void Another_rate_keeps_the_length_and_the_tones_that_fit(int rate, int tone, double least, double most)
    {
        short[] samples = [.. Enumerable.Range(0, rate).Select(i => (short)(10000 * Math.Sin(2 * Math.PI * tone * i / rate)))];

        Wave result = new Wave(rate, samples).AtRate(24000);

        Assert.Equal((24000, 24000), (result.Rate, result.Samples.Length));
        double level = Math.Sqrt(result.Samples[1000..^1000].Average(s => (double)s * s)) / (10000 / Math.Sqrt(2));
        Assert.InRange(level, least, most);
    }

    [Fact]
    public void An_empty_sound_has_another_rate_too() => Assert.Empty(new Wave(48000, []).AtRate(24000).Samples);

    [Fact]
    public void Polish_cuts_the_silence_and_gives_all_voices_the_same_level()
    {
        short[] silence = new short[500];
        static short[] Tone(short level) => [.. Enumerable.Repeat(level, 1000)];

        Wave quiet = new Wave(1000, [.. silence, .. Tone(1000), .. silence]).Polish(volume: 100);
        Wave loud = new Wave(1000, [.. silence, .. Tone(20000), .. silence]).Polish(volume: 100);

        Assert.InRange(quiet.Samples.Length, 1000, 1100);
        Assert.Equal(quiet.Samples.Max(), loud.Samples.Max(), 5.0);
        Assert.Empty(new Wave(1000, silence).Polish(volume: 100).Samples);
    }

    [Fact]
    public void Half_the_volume_gives_half_the_level()
    {
        var wave = new Wave(1000, [.. Enumerable.Repeat((short)5000, 1000)]);

        Assert.Equal(wave.Polish(volume: 100).Samples.Max() / 2.0, wave.Polish(volume: 50).Samples.Max(), 2.0);
    }

    [Fact]
    public void Join_puts_each_pause_after_its_sound()
    {
        var one = new Wave(10, [1, 1]);

        var joined = Wave.Join([(one, TimeSpan.FromSeconds(0.2)), (one, TimeSpan.Zero)]);

        Assert.Equal([1, 1, 0, 0, 1, 1], joined.Samples);
        Assert.Throws<DataException>(() => Wave.Join([(one, TimeSpan.Zero), (new Wave(20, [1]), TimeSpan.Zero)]));
    }
}
