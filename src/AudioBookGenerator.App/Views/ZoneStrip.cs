using System.Windows.Input;
using AudioBookGenerator.ViewModels.Audiobooks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AudioBookGenerator.App.Views;

/// <summary>The track of a slider with two handles, and the names of its parts below it. A click on a part chooses it.</summary>
internal sealed class ZoneStrip : Control
{
    public static readonly StyledProperty<IReadOnlyList<SpeakerZone>?> ZonesProperty =
        AvaloniaProperty.Register<ZoneStrip, IReadOnlyList<SpeakerZone>?>(nameof(Zones));

    public static readonly StyledProperty<double> FromProperty = AvaloniaProperty.Register<ZoneStrip, double>(nameof(From));

    public static readonly StyledProperty<double> ToProperty = AvaloniaProperty.Register<ZoneStrip, double>(nameof(To));

    public static readonly StyledProperty<ICommand?> CommandProperty = AvaloniaProperty.Register<ZoneStrip, ICommand?>(nameof(Command));

    /// <summary>Half of a handle: its middle cannot go nearer to the end of the slider.</summary>
    private const double Inset = 10;

    /// <summary>Where the slider of the theme has the middle of its handle.</summary>
    private const double TrackMiddle = 26;

    private const double LineHeight = 4;
    private const double IconTop = 40;
    private const double TextTop = 53;
    private const double TextSize = 11;

    private static readonly Cursor s_hand = new(StandardCursorType.Hand);

    static ZoneStrip() => AffectsRender<ZoneStrip>(ZonesProperty, FromProperty, ToProperty);

    public ZoneStrip()
    {
        Cursor = s_hand;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public IReadOnlyList<SpeakerZone>? Zones
    {
        get => GetValue(ZonesProperty);
        set => SetValue(ZonesProperty, value);
    }

    public double From
    {
        get => GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    public double To
    {
        get => GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    /// <summary>Gets the zone of a click.</summary>
    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    private double LastStep => Math.Max(1, Zones is [.., { } last] ? last.Last : 1);

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        IBrush brush = LaneBrushes.Find(this, "SubtleTextBrush");
        foreach (SpeakerZone zone in Zones ?? [])
        {
            (double left, double right) = EdgesOf(zone);
            double width = right - left;
            using (context.PushOpacity(0.5))
            {
                context.FillRectangle(brush, new Rect(left + 1, TrackMiddle - (LineHeight / 2), Math.Max(1, width - 2), LineHeight), 2);
            }

            if (width >= SignalBars.BarsSize.Width)
            {
                SignalBars.Draw(context, brush, new Point(left + ((width - SignalBars.BarsSize.Width) / 2), IconTop), zone.Level);
            }

            var text = new FormattedText(
                zone.Name, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, TextSize, brush);

            if (width >= text.Width)
            {
                context.DrawText(text, new Point(left + ((width - text.Width) / 2), TextTop));
            }
        }

        double from = PlaceOf(From);
        var chosen = new Rect(from, TrackMiddle - (LineHeight / 2), Math.Max(0, PlaceOf(To) - from), LineHeight);
        context.FillRectangle(LaneBrushes.Find(this, "AccentTextBrush"), chosen);
    }

    protected override Size MeasureOverride(Size availableSize) => new(0, TextTop + TextSize + 5);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        double x = e.GetPosition(this).X;
        if (Zones?.FirstOrDefault(z => EdgesOf(z).Right >= x) is { } zone)
        {
            Command?.Execute(zone);
            e.Handled = true;
        }
    }

    /// <summary>A zone goes from half a step before its first step to half a step after its last one.</summary>
    private (double Left, double Right) EdgesOf(SpeakerZone zone) =>
        (zone.First == 0 ? 0 : PlaceOf(zone.First - 0.5), zone.Last >= LastStep ? Bounds.Width : PlaceOf(zone.Last + 0.5));

    private double PlaceOf(double step) => Inset + ((Bounds.Width - (2 * Inset)) * step / LastStep);
}
