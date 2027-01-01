using AudioBookGenerator.ViewModels.Audiobooks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AudioBookGenerator.App.Views;

/// <summary>The color of a character in the audio graph, beside its name. It is a ring for a character without a voice.</summary>
internal sealed class LaneDot : Control
{
    public static readonly StyledProperty<LaneViewModel?> LaneProperty = AvaloniaProperty.Register<LaneDot, LaneViewModel?>(nameof(Lane));

    static LaneDot() => AffectsRender<LaneDot>(LaneProperty);

    public LaneDot() => ActualThemeVariantChanged += (_, _) => InvalidateVisual();

    public LaneViewModel? Lane
    {
        get => GetValue(LaneProperty);
        set => SetValue(LaneProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        IBrush brush = LaneBrushes.Of(this, Lane);
        var circle = new Rect(Bounds.Size);
        if (Lane is { HasVoice: true })
        {
            context.DrawEllipse(brush, pen: null, circle);
        }
        else
        {
            context.DrawEllipse(brush: null, new Pen(brush, 1.5), circle.Deflate(0.75));
        }
    }
}
