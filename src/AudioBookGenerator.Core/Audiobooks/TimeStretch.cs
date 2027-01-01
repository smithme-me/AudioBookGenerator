namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>
/// Another speed with the same pitch, by waveform similarity overlap-add (WSOLA). It joins whole pieces of the recording. The speech
/// server has a phase vocoder for this, which blurs the pulses of a voice and makes it sound like a robot.
/// </summary>
internal static class TimeStretch
{
    /// <summary>Two periods of a very low voice fit in a step.</summary>
    private const double StepSeconds = 0.02;

    /// <summary>One period of a low voice, so that there is always a place where the waves fit.</summary>
    private const double SearchSeconds = 0.0125;

    /// <summary>Enough for the pitch of a voice. The first search skips the samples between.</summary>
    private const int CoarseRate = 6000;

    /// <param name="samples">The sound.</param>
    /// <param name="rate">Its samples in a second.</param>
    /// <param name="pace">Percent of the speed.</param>
    public static short[] Apply(short[] samples, int rate, int pace)
    {
        int step = (int)(rate * StepSeconds);
        int search = (int)(rate * SearchSeconds);
        if (pace == 100 || step == 0 || samples.Length < (step * 2) + search)
        {
            return samples;
        }

        short[] result = new short[(int)(samples.Length * 100L / pace)];
        samples.AsSpan(0, Math.Min(step, result.Length)).CopyTo(result);
        int last = samples.Length - (step * 2);
        int next = step;
        for (int start = step; start < result.Length; start += step)
        {
            int wanted = (int)(start * (long)pace / 100);
            int from = Math.Clamp(wanted - search, 0, last);
            int to = Math.Clamp(wanted + search, 0, last);
            int found = Find(samples, next, step, from, to, Math.Max(1, rate / CoarseRate));
            Blend(samples, next, found, result.AsSpan(start, Math.Min(step, result.Length - start)), step);
            next = found + step;
        }

        return result;
    }

    /// <summary>The place whose wave is most like the one that would come next.</summary>
    private static int Find(short[] samples, int next, int length, int from, int to, int stride)
    {
        int coarse = Best(samples, next, length, from, to, stride);
        return stride == 1 ? coarse : Best(samples, next, length, Math.Max(from, coarse - stride), Math.Min(to, coarse + stride), 1);
    }

    private static int Best(short[] samples, int next, int length, int from, int to, int stride)
    {
        int best = from;
        double most = double.NegativeInfinity;
        for (int place = from; place <= to; place += stride)
        {
            double likeness = Likeness(samples.AsSpan(next, length), samples.AsSpan(place, length), stride);
            if (likeness > most)
            {
                (best, most) = (place, likeness);
            }
        }

        return best;
    }

    private static double Likeness(ReadOnlySpan<short> one, ReadOnlySpan<short> other, int stride)
    {
        long product = 0;
        long power = 1;
        for (int i = 0; i < one.Length; i += stride)
        {
            product += one[i] * other[i];
            power += other[i] * other[i];
        }

        return product / Math.Sqrt(power);
    }

    private static void Blend(short[] samples, int fading, int rising, Span<short> result, int step)
    {
        for (int i = 0; i < result.Length; i++)
        {
            double part = 0.5 - (0.5 * Math.Cos(Math.PI * i / step));
            result[i] = (short)((samples[fading + i] * (1 - part)) + (samples[rising + i] * part));
        }
    }
}
