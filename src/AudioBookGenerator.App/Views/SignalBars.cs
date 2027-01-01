using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AudioBookGenerator.App.Views;

/// <summary>The level of a character, as the bars of a phone signal: 4 for a main character, and 1 for a one-off.</summary>
internal sealed class SignalBars : Control
{
    public static readonly StyledProperty<int> LevelProperty = AvaloniaProperty.Register<SignalBars, int>(nameof(Level));

    internal static readonly Size BarsSize = new((Bars * BarWidth) + ((Bars - 1) * Gap), 11);

    private const int Bars = 4;
    private const double BarWidth = 3;
    private const double Gap = 1.5;

    static SignalBars() => AffectsRender<SignalBars>(LevelProperty);

    public SignalBars() => ActualThemeVariantChanged += (_, _) => InvalidateVisual();

    public int Level
    {
        get => GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        // Without it, the pointer finds only the bars, and the tip comes and goes.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (Level > 0)
        {
            Draw(context, LaneBrushes.Find(this, "SubtleTextBrush"), default, Level);
        }
    }

    internal static void Draw(DrawingContext context, IBrush brush, Point corner, int level)
    {
        for (int bar = 0; bar < Bars; bar++)
        {
            double height = BarsSize.Height * (bar + 1) / Bars;
            var shape = new Rect(corner.X + (bar * (BarWidth + Gap)), corner.Y + BarsSize.Height - height, BarWidth, height);
            using (context.PushOpacity(bar < level ? 1 : 0.25))
            {
                context.FillRectangle(brush, shape, 1);
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize) => BarsSize;
}
