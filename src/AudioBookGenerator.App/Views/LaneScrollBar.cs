using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace AudioBookGenerator.App.Views;

/// <summary>Moves the lines of all rows of the audio graph, when there are too many to show. The titles stay in their place.</summary>
internal sealed class LaneScrollBar : ScrollBar
{
    public static readonly StyledProperty<int> LanesProperty = AvaloniaProperty.Register<LaneScrollBar, int>(nameof(Lanes));

    public static readonly StyledProperty<double> ViewProperty = AvaloniaProperty.Register<LaneScrollBar, double>(nameof(View));

    public LaneScrollBar()
    {
        Orientation = Orientation.Horizontal;
        AllowAutoHide = false;
        IsVisible = false;
        SmallChange = TrackView.LaneWidth;
    }

    public int Lanes
    {
        get => GetValue(LanesProperty);
        set => SetValue(LanesProperty, value);
    }

    /// <summary>The width that the lines have on the page.</summary>
    public double View
    {
        get => GetValue(ViewProperty);
        set => SetValue(ViewProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(ScrollBar);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LanesProperty || change.Property == ViewProperty)
        {
            Maximum = Math.Max(0, (Lanes * TrackView.LaneWidth) - View);
            LargeChange = View;
            ViewportSize = View;
            IsVisible = Maximum > 0;
        }
    }
}
