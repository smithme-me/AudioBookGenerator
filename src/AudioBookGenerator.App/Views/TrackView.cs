using AudioBookGenerator.ViewModels.Audiobooks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AudioBookGenerator.App.Views;

/// <summary>Draws one row of the audio graph. The rows have the same height, so a curve between two rows meets itself at their edge.</summary>
internal sealed class TrackView : Control
{
    public static readonly StyledProperty<GraphTrack?> TrackProperty = AvaloniaProperty.Register<TrackView, GraphTrack?>(nameof(Track));

    public static readonly StyledProperty<bool> IsSelectedProperty = AvaloniaProperty.Register<TrackView, bool>(nameof(IsSelected));

    public static readonly StyledProperty<double> OffsetProperty = AvaloniaProperty.Register<TrackView, double>(nameof(Offset));

    public static readonly StyledProperty<LaneViewModel?> OpenLaneProperty =
        AvaloniaProperty.Register<TrackView, LaneViewModel?>(nameof(OpenLane));

    internal const double LaneWidth = 18;

    private const double RowHeight = 32;
    private const double PointRadius = 5.5;

    /// <summary>How far beside a line a click still means the line.</summary>
    private const double Reach = 6;

    /// <summary>A dot and its gap are 4 high, which is a whole part of the row. So the dots go on in the next row.</summary>
    private static readonly DashStyle s_dots = new([1, 5.0 / 3], 0);

    private static readonly Cursor s_hand = new(StandardCursorType.Hand);

    private LaneViewModel? _pressed;

    static TrackView()
    {
        AffectsRender<TrackView>(TrackProperty, IsSelectedProperty, OffsetProperty, OpenLaneProperty);
        AffectsMeasure<TrackView>(TrackProperty);
    }

    public TrackView()
    {
        ClipToBounds = true;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    /// <summary>A click on a line. The large point of a chapter is a part of the row, which takes the click.</summary>
    public event EventHandler<LaneClickEventArgs>? LaneClick;

    public GraphTrack? Track
    {
        get => GetValue(TrackProperty);
        set => SetValue(TrackProperty, value);
    }

    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>How far the lines are scrolled.</summary>
    public double Offset
    {
        get => GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }

    /// <summary>The line that stands out, because its card is open.</summary>
    public LaneViewModel? OpenLane
    {
        get => GetValue(OpenLaneProperty);
        set => SetValue(OpenLaneProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize) =>
        new(Math.Min((Track?.Lanes.Count ?? 0) * LaneWidth, availableSize.Width), RowHeight);

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        LaneViewModel? lane = LaneAt(e.GetPosition(this));
        Cursor = lane is null ? null : s_hand;
        ToolTip.SetTip(this, lane?.Name);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        bool isPlain = e.KeyModifiers == KeyModifiers.None && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
        _pressed = isPlain ? LaneAt(e.GetPosition(this)) : null;
        e.Handled = _pressed is not null;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pressed is { } lane)
        {
            _pressed = null;
            e.Handled = true;
            if (LaneAt(e.GetPosition(this)) == lane)
            {
                LaneClick?.Invoke(this, new LaneClickEventArgs(lane));
            }
        }
    }

    public override void Render(DrawingContext context)
    {
        if (Track is not { } track)
        {
            return;
        }

        // Without it, the pointer finds only the lines themselves.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        foreach (LaneMark mark in track.Marks.Where(m => CenterOf(m.Lane) > -LaneWidth && CenterOf(m.Lane) < Bounds.Width + LaneWidth))
        {
            DrawMark(context, mark, track.Lanes[mark.Lane]);
        }

        if (track.Lane is not { } lane)
        {
            return;
        }

        const double Middle = RowHeight / 2;
        DrawPath(context, track, track.Above, lane, Middle - RowHeight);
        DrawPath(context, track, lane, track.Below, Middle);
        if (track.IsChapter)
        {
            var center = new Point(CenterOf(lane), Middle);
            context.DrawEllipse(LaneBrushes.Of(this, track.Lanes[lane]), pen: null, center, PointRadius, PointRadius);
            if (IsSelected)
            {
                var ring = new Pen(LaneBrushes.Find(this, "AccentTextBrush"), 1.5);
                context.DrawEllipse(brush: null, ring, center, PointRadius + 2.5, PointRadius + 2.5);
            }
        }
    }

    private double CenterOf(int lane) => ((lane + 0.5) * LaneWidth) - Offset;

    private LaneViewModel? LaneAt(Point point)
    {
        int lane = (int)Math.Floor((point.X + Offset) / LaneWidth);
        if (Track is not { } track || track.Marks.ElementAtOrDefault(lane) is not { } mark || Math.Abs(point.X - CenterOf(lane)) > Reach)
        {
            return null;
        }

        double fromMiddle = point.Y - (RowHeight / 2);
        bool isLine = mark.IsHere || (fromMiddle < 0 ? mark.ComesFromAbove : mark.GoesOnBelow);
        bool isPoint = track.IsChapter && track.Lane == lane && Math.Abs(fromMiddle) <= PointRadius + 2;
        return isLine && !isPoint ? track.Lanes[lane] : null;
    }

    /// <summary>Paler than the narration: where the character is in the story. Dots tell that it has no voice.</summary>
    private void DrawMark(DrawingContext context, LaneMark mark, LaneViewModel lane)
    {
        IBrush brush = LaneBrushes.Of(this, lane);
        double x = CenterOf(mark.Lane);
        double opacity = lane.HasVoice ? 0.35 : 0.7;
        using (context.PushOpacity(lane == OpenLane ? 1 : opacity))
        {
            double top = mark.ComesFromAbove ? 0 : RowHeight / 2;
            double bottom = mark.GoesOnBelow ? RowHeight : RowHeight / 2;
            var pen = new Pen(brush, lane == OpenLane ? 3 : 1.5, lane.HasVoice || lane == OpenLane ? null : s_dots);
            context.DrawLine(pen, new Point(x, top), new Point(x, bottom));
        }

        if (mark.IsHere)
        {
            context.DrawEllipse(brush, pen: null, new Point(x, RowHeight / 2), 2.5, 2.5);
        }
    }

    /// <summary>From the middle of a row to the middle of the next one. The color is that of the line that leaves the narrator.</summary>
    private void DrawPath(DrawingContext context, GraphTrack track, int? from, int? to, double top)
    {
        if (from is not { } start || to is not { } end)
        {
            return;
        }

        var pen = new Pen(LaneBrushes.Of(this, track.Lanes[Math.Max(start, end)]), 2.5, lineCap: PenLineCap.Round);
        var line = new StreamGeometry();
        using (StreamGeometryContext path = line.Open())
        {
            double middle = top + (RowHeight / 2);
            path.BeginFigure(new Point(CenterOf(start), top), isFilled: false);

            path.CubicBezierTo(
                new Point(CenterOf(start), middle), new Point(CenterOf(end), middle), new Point(CenterOf(end), top + RowHeight));

            path.EndFigure(isClosed: false);
        }

        context.DrawGeometry(brush: null, pen, line);
    }
}
