using System.Numerics;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace AudioBookGenerator.App.Views;

/// <summary>
/// The colors of the characters in the audio graph, by Glasbey's method: the next color is the one on the color wheel that is
/// the furthest from all colors before it. After the last color, the first one comes back.
/// </summary>
internal static class LaneColors
{
    /// <summary>In Oklab. Below it, two thin lines look the same.</summary>
    private const float LeastDistance = 0.08f;

    private const int HueStep = 5;

    /// <summary>The narrator and the lines that are not in use, which no character may look like.</summary>
    private static readonly Shade[] s_greys =
    [
        new(new Vector3(0.477f, 0, 0), new Vector3(0.83f, 0, 0)),
        new(new Vector3(0.63f, 0, 0), new Vector3(0.70f, 0, 0)),
    ];

    /// <summary>Lightness and saturation in each theme, with contrast to its background. The strong colors come first.</summary>
    private static readonly (Vector2 Light, Vector2 Dark)[] s_rings =
    [
        (new(0.64f, 0.25f), new(0.72f, 0.25f)),
        (new(0.46f, 0.25f), new(0.59f, 0.25f)),
        (new(0.64f, 0.10f), new(0.82f, 0.10f)),
        (new(0.46f, 0.10f), new(0.62f, 0.10f)),
    ];

    private static readonly (IBrush Light, IBrush Dark)[] s_brushes = [.. Choose().Select(s => (BrushOf(s.Light), BrushOf(s.Dark)))];

    public static int Count => s_brushes.Length;

    /// <param name="number">From 1.</param>
    /// <param name="isDark">True for the dark theme.</param>
    public static IBrush Of(int number, bool isDark)
    {
        (IBrush light, IBrush dark) = s_brushes[(number - 1) % Count];
        return isDark ? dark : light;
    }

    private static List<Shade> Choose()
    {
        var chosen = new List<Shade>();
        foreach ((Vector2 light, Vector2 dark) in s_rings)
        {
            Shade[] ring = [.. Enumerable.Range(0, 360 / HueStep).Select(i => new Shade(OnWheel(light, i * HueStep), OnWheel(dark, i * HueStep)))];
            Shade next = ring.MaxBy(s => ScoreOf(chosen, s));
            while (ScoreOf(chosen, next) >= LeastDistance)
            {
                chosen.Add(next);
                next = ring.MaxBy(s => ScoreOf(chosen, s));
            }
        }

        return chosen;
    }

    /// <summary>Neighbors must also differ without red and green, for color-blind people.</summary>
    private static float ScoreOf(List<Shade> chosen, Shade shade)
    {
        float nearest = s_greys.Concat(chosen).Min(shade.DistanceTo);
        return chosen.Count == 0 ? nearest : Math.Min(nearest, shade.WithoutRedGreen().DistanceTo(chosen[^1].WithoutRedGreen()));
    }

    /// <summary>The color in Oklab, with less saturation where a screen cannot show it.</summary>
    private static Vector3 OnWheel(Vector2 ring, int hue)
    {
        (float sin, float cos) = MathF.SinCos(hue * MathF.PI / 180);
        float saturation = ring.Y;
        Vector3 lab = At(saturation);
        while (!IsOnScreen(ToLinearRgb(lab)))
        {
            saturation -= 0.005f;
            lab = At(saturation);
        }

        return lab;

        Vector3 At(float chroma) => new(ring.X, chroma * cos, chroma * sin);
    }

    private static bool IsOnScreen(Vector3 rgb) => rgb == Vector3.Clamp(rgb, Vector3.Zero, Vector3.One);

    /// <summary>The numbers are from the definition of Oklab: https://bottosson.github.io/posts/oklab/.</summary>
    private static Vector3 ToLinearRgb(Vector3 lab)
    {
        var roots = new Vector3(
            Vector3.Dot(lab, new Vector3(1, 0.3963377774f, 0.2158037573f)),
            Vector3.Dot(lab, new Vector3(1, -0.1055613458f, -0.0638541728f)),
            Vector3.Dot(lab, new Vector3(1, -0.0894841775f, -1.2914855480f)));

        Vector3 cones = roots * roots * roots;
        return new Vector3(
            Vector3.Dot(cones, new Vector3(4.0767416621f, -3.3077115913f, 0.2309699292f)),
            Vector3.Dot(cones, new Vector3(-1.2684380046f, 2.6097574011f, -0.3413193965f)),
            Vector3.Dot(cones, new Vector3(-0.0041960863f, -0.7034186147f, 1.7076147010f)));
    }

    private static ImmutableSolidColorBrush BrushOf(Vector3 lab)
    {
        Vector3 rgb = ToLinearRgb(lab);
        return new ImmutableSolidColorBrush(Color.FromRgb(ToByte(rgb.X), ToByte(rgb.Y), ToByte(rgb.Z)));
    }

    /// <summary>The curve of sRGB.</summary>
    private static byte ToByte(float linear)
    {
        float value = linear <= 0.0031308f ? 12.92f * linear : (1.055f * MathF.Pow(linear, 1 / 2.4f)) - 0.055f;
        return (byte)MathF.Round(255 * value);
    }

    /// <summary>One hue as each theme shows it, in Oklab: lightness, green to red, blue to yellow.</summary>
    private readonly record struct Shade(Vector3 Light, Vector3 Dark)
    {
        public float DistanceTo(Shade other) => Math.Min(Vector3.Distance(Light, other.Light), Vector3.Distance(Dark, other.Dark));

        public Shade WithoutRedGreen() => new(Light with { Y = 0 }, Dark with { Y = 0 });
    }
}
