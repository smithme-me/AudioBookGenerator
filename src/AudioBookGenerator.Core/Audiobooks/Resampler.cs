namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Changes the sample rate with a windowed sinc filter, so that high tones do not come back as noise.</summary>
internal static class Resampler
{
    /// <summary>The zero crossings of the filter on each side. More is sharper and slower.</summary>
    private const int Reach = 12;

    public static short[] Apply(short[] samples, int from, int to)
    {
        double step = (double)from / to;

        // A lower rate has no place for the tones above half of it.
        double cutoff = Math.Min(1, 1 / step);
        double width = Reach / cutoff;
        short[] result = new short[(int)((long)samples.Length * to / from)];
        for (int i = 0; i < result.Length; i++)
        {
            double center = i * step;
            int first = Math.Max(0, (int)Math.Ceiling(center - width));
            int last = Math.Min(samples.Length - 1, (int)Math.Floor(center + width));
            double sum = 0;
            double weights = 0;
            for (int j = first; j <= last; j++)
            {
                double weight = WeightOf((j - center) * cutoff);
                sum += samples[j] * weight;
                weights += weight;
            }

            result[i] = (short)Math.Clamp(sum / weights, short.MinValue, short.MaxValue);
        }

        return result;
    }

    private static double WeightOf(double distance)
    {
        double angle = Math.PI * distance;
        double sinc = Math.Abs(angle) < 1e-9 ? 1 : Math.Sin(angle) / angle;
        return sinc * (0.5 + (0.5 * Math.Cos(angle / Reach)));
    }
}
