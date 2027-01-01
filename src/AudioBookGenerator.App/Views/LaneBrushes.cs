using AudioBookGenerator.ViewModels.Audiobooks;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace AudioBookGenerator.App.Views;

/// <summary>The color of each line in the audio graph. Only a speaker in use has a color.</summary>
internal static class LaneBrushes
{
    public static IBrush Of(Control control, LaneViewModel? lane)
    {
        if (lane is not { IsInUse: true })
        {
            return Find(control, "TimelinePointBrush");
        }

        return lane.Number == 0 ? Find(control, "NarratorBrush") : LaneColors.Of(lane.Number, control.ActualThemeVariant == ThemeVariant.Dark);
    }

    public static IBrush Find(Control control, string key) =>
        control.FindResource(control.ActualThemeVariant, key) as IBrush ?? Brushes.Gray;
}
