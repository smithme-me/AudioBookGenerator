using System.ComponentModel;
using System.Globalization;
using AudioBookGenerator.ViewModels.Characters;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AudioBookGenerator.App.Views;

/// <summary>A recording as bars, with the marked part. The boxes for the start and the end do the same with the keyboard.</summary>
internal sealed class WaveStrip : Control
{
    public static readonly StyledProperty<SampleImportViewModel?> ImportProperty =
        AvaloniaProperty.Register<WaveStrip, SampleImportViewModel?>(nameof(Import));

    public static readonly StyledProperty<IBrush?> ShapeBrushProperty = AvaloniaProperty.Register<WaveStrip, IBrush?>(nameof(ShapeBrush));

    public static readonly StyledProperty<IBrush?> TextBrushProperty = AvaloniaProperty.Register<WaveStrip, IBrush?>(nameof(TextBrush));

    /// <summary>For the scroll bar, in seconds as the other two.</summary>
    public static readonly StyledProperty<double> ViewStartProperty = AvaloniaProperty.Register<WaveStrip, double>(nameof(ViewStart));

    public static readonly StyledProperty<double> ViewLengthProperty =
        AvaloniaProperty.Register<WaveStrip, double>(nameof(ViewLength), defaultValue: 1);

    public static readonly StyledProperty<double> LastViewStartProperty =
        AvaloniaProperty.Register<WaveStrip, double>(nameof(LastViewStart));

    private const double BarWidth = 2;
    private const double BarStep = 3;
    private const double HandleReach = 8;
    private const double ScaleHeight = 20;
    private const double TextSize = 11;
    private const double LabelRoom = 60;
    private const double ZoomStep = 1.25;
    private const double ShortestView = 2;

    /// <summary>In seconds.</summary>
    private static readonly double[] s_scales = [0.5, 1, 2, 5, 10, 30, 60, 120];

    private static readonly Cursor s_hand = new(StandardCursorType.Hand);
    private static readonly Cursor s_resize = new(StandardCursorType.SizeWestEast);

    private Grip _grip;

    /// <summary>From the start of the marked part to the pointer, in seconds.</summary>
    private double _offset;

    static WaveStrip() => AffectsRender<WaveStrip>(
        ImportProperty, ShapeBrushProperty, TextBrushProperty, ViewStartProperty, ViewLengthProperty);

    public WaveStrip()
    {
        Cursor = s_hand;
        ClipToBounds = true;
    }

    private enum Grip
    {
        None,
        Start,
        End,
        Part,
    }

    public SampleImportViewModel? Import
    {
        get => GetValue(ImportProperty);
        set => SetValue(ImportProperty, value);
    }

    public IBrush? ShapeBrush
    {
        get => GetValue(ShapeBrushProperty);
        set => SetValue(ShapeBrushProperty, value);
    }

    public IBrush? TextBrush
    {
        get => GetValue(TextBrushProperty);
        set => SetValue(TextBrushProperty, value);
    }

    /// <summary>Where the part of the recording starts that shows.</summary>
    public double ViewStart
    {
        get => GetValue(ViewStartProperty);
        set => SetValue(ViewStartProperty, value);
    }

    public double ViewLength
    {
        get => GetValue(ViewLengthProperty);
        set => SetValue(ViewLengthProperty, value);
    }

    /// <summary>0 while the whole recording shows.</summary>
    public double LastViewStart
    {
        get => GetValue(LastViewStartProperty);
        set => SetValue(LastViewStartProperty, value);
    }

    private double WaveHeight => Math.Max(0, Bounds.Height - ScaleHeight);

    public override void Render(DrawingContext context)
    {
        // Also makes the empty parts take the pointer.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (Import is not { } import)
        {
            return;
        }

        double start = PlaceOf(import.Start);
        double end = PlaceOf(import.End);
        using (context.PushOpacity(0.15))
        {
            context.DrawRectangle(ShapeBrush, pen: null, new Rect(start, 0, end - start, WaveHeight));
        }

        DrawBars(context, import, start, end);
        DrawScale(context);
        DrawHandle(context, start);
        DrawHandle(context, end);
    }

    internal double PlaceOf(double seconds) => (seconds - ViewStart) / ViewLength * Bounds.Width;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != ImportProperty)
        {
            return;
        }

        (SampleImportViewModel? old, SampleImportViewModel? import) = change.GetOldAndNewValue<SampleImportViewModel?>();
        if (old is not null)
        {
            old.PropertyChanged -= OnImportChanged;
        }

        if (import is not null)
        {
            import.PropertyChanged += OnImportChanged;
            Show(0, import.Length, import.Length);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (Import is not { } import || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        double x = e.GetPosition(this).X;
        double time = TimeAt(x);
        _grip = GripAt(import, x);
        if (_grip == Grip.None)
        {
            import.MoveTo(time - ((import.End - import.Start) / 2));
            _grip = Grip.Part;
        }

        _offset = time - (_grip == Grip.End ? import.End : import.Start);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (Import is not { } import)
        {
            return;
        }

        double x = e.GetPosition(this).X;
        double place = TimeAt(Math.Clamp(x, 0, Bounds.Width)) - _offset;
        switch (_grip)
        {
            case Grip.Start:
                import.Start = place;
                break;
            case Grip.End:
                import.End = place;
                break;
            case Grip.Part:
                import.MoveTo(place);
                break;
            default:
                Cursor = GripAt(import, x) is Grip.Start or Grip.End ? s_resize : s_hand;
                break;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _grip = Grip.None;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _grip = Grip.None;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (Import is not { } import || Bounds.Width <= 0)
        {
            return;
        }

        bool isSideways = e.KeyModifiers.HasFlag(KeyModifiers.Shift) || Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y);
        double x = e.GetPosition(this).X;
        double turn = isSideways && e.Delta.Y == 0 ? e.Delta.X : e.Delta.Y;

        double length = isSideways
            ? ViewLength
            : Math.Clamp(ViewLength * Math.Pow(ZoomStep, -turn), Math.Min(ShortestView, import.Length), import.Length);

        // A zoom keeps the sound below the pointer in its place.
        double start = isSideways ? ViewStart - (turn * ViewLength / 10) : TimeAt(x) - (x / Bounds.Width * length);
        Show(start, length, import.Length);
        e.Handled = true;
    }

    private void Show(double start, double length, double whole)
    {
        // The limit comes before the value: the scroll bar cuts a value to the limit that it has at that time.
        double last = Math.Max(0, whole - length);
        ViewLength = length;
        LastViewStart = last;
        ViewStart = Math.Max(0, Math.Min(start, last));
    }

    private void OnImportChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    private double TimeAt(double x) => Bounds.Width <= 0 ? ViewStart : ViewStart + (x / Bounds.Width * ViewLength);

    private Grip GripAt(SampleImportViewModel import, double x)
    {
        double start = PlaceOf(import.Start);
        double end = PlaceOf(import.End);

        // A part of a long recording is narrow, and its middle must stay free to move it.
        double reach = Math.Min(HandleReach, (end - start) / 3);
        if (x >= start - HandleReach && x <= start + reach)
        {
            return Grip.Start;
        }

        if (x >= end - reach && x <= end + HandleReach)
        {
            return Grip.End;
        }

        return x > start && x < end ? Grip.Part : Grip.None;
    }

    private void DrawBars(DrawingContext context, SampleImportViewModel import, double start, double end)
    {
        for (double x = 0; x < Bounds.Width; x += BarStep)
        {
            double height = Math.Max(1, PeakOf(import, TimeAt(x), TimeAt(x + BarStep)) * (WaveHeight - 8));
            bool isMarked = x + BarWidth > start && x < end;
            using (context.PushOpacity(isMarked ? 1 : 0.45))
            {
                context.DrawRectangle(
                    isMarked ? ShapeBrush : TextBrush, pen: null, new Rect(x, (WaveHeight - height) / 2, BarWidth, height));
            }
        }
    }

    private static double PeakOf(SampleImportViewModel import, double from, double to)
    {
        IReadOnlyList<float> peaks = import.Peaks;
        int first = Math.Clamp((int)(from / import.Length * peaks.Count), 0, peaks.Count - 1);
        int last = Math.Clamp((int)(to / import.Length * peaks.Count), first + 1, peaks.Count);
        float highest = 0;
        for (int i = first; i < last; i++)
        {
            highest = Math.Max(highest, peaks[i]);
        }

        return highest;
    }

    private void DrawHandle(DrawingContext context, double x)
    {
        context.DrawRectangle(ShapeBrush, pen: null, new Rect(x - 1, 0, 2, WaveHeight));
        context.DrawRectangle(ShapeBrush, pen: null, new RoundedRect(new Rect(x - 4, (WaveHeight / 2) - 14, 8, 28), 4));
    }

    private void DrawScale(DrawingContext context)
    {
        double least = LabelRoom * ViewLength / Math.Max(1, Bounds.Width);
        double step = s_scales.FirstOrDefault(s => s >= least, s_scales[^1]);
        for (double time = Math.Ceiling(ViewStart / step) * step; time < ViewStart + ViewLength; time += step)
        {
            var text = new FormattedText(
                SampleImportViewModel.TextOf(time),
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                Typeface.Default,
                TextSize,
                TextBrush);

            double x = PlaceOf(time);
            using (context.PushOpacity(0.5))
            {
                context.DrawRectangle(TextBrush, pen: null, new Rect(x, WaveHeight, 1, 5));
            }

            context.DrawText(text, new Point(x + 4, WaveHeight + 3));
        }
    }
}
