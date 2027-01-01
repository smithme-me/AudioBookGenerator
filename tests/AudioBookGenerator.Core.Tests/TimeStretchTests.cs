using AudioBookGenerator.Core.Audiobooks;

namespace AudioBookGenerator.Core.Tests;

public sealed class TimeStretchTests
{
    private const int Rate = 24000;
    private const int Period = 240;

    /// <summary>As the vocal cords do: a sharp pulse that fades until the next one.</summary>
    private static Wave Buzz { get; } = new(Rate, [.. Enumerable.Range(0, Rate).Select(i => (short)(20000 * Math.Exp(-(i % Period) / 30.0)))]);

    [Theory]
    [InlineData(70)]
    [InlineData(95)]
    [InlineData(130)]
    public void Another_pace_changes_the_length_and_keeps_each_pulse_and_the_pitch(int pace)
    {
        Wave stretched = Buzz.AtPace(pace);

        Assert.Equal(100.0 / pace, stretched.Length.TotalSeconds, 0.001);
        int[] pulses = [.. Enumerable.Range(1, stretched.Samples.Length - 1).Where(i => stretched.Samples[i] - stretched.Samples[i - 1] > 15000)];
        Assert.InRange(pulses.Length, (stretched.Samples.Length / Period) - 2, (stretched.Samples.Length / Period) + 1);
        Assert.All(pulses.Zip(pulses.Skip(1)), p => Assert.Equal(Period, p.Second - p.First));
    }

    [Fact]
    public void The_normal_pace_changes_nothing() => Assert.Same(Buzz.Samples, Buzz.AtPace(100).Samples);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1259)]
    public void A_sound_that_is_too_short_to_stretch_stays_as_it_is(int length)
    {
        var wave = new Wave(Rate, new short[length]);

        Assert.Equal(length, wave.AtPace(70).Samples.Length);
    }

    [Theory]
    [InlineData(1260, 70)]
    [InlineData(1260, 130)]
    [InlineData(5001, 70)]
    [InlineData(5001, 130)]
    public void The_loudest_sound_of_any_length_stays_inside_the_limits(int length, int pace)
    {
        var wave = new Wave(Rate, [.. Enumerable.Range(0, length).Select(i => i % 200 < 100 ? short.MinValue : short.MaxValue)]);

        short[] samples = wave.AtPace(pace).Samples;

        Assert.Equal(length * 100 / pace, samples.Length);
        Assert.Equal(short.MinValue, samples.Min());
        Assert.InRange(samples.Max(), short.MaxValue - 1, short.MaxValue);
    }
}
