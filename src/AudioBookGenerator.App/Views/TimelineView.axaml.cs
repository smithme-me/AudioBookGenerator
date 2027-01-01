using AudioBookGenerator.ViewModels.Timeline;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AudioBookGenerator.App.Views;

internal sealed partial class TimelineView : UserControl
{
    public TimelineView() => InitializeComponent();

    /// <summary>The cursor goes into a pin that the user just added. Before its layout, the page would scroll to a wrong place.</summary>
    private void OnPinLoaded(object? sender, RoutedEventArgs e)
    {
        if (IsEffectivelyVisible && sender is TextBox { DataContext: PinViewModel { IsNew: true } } box)
        {
            box.Focus();
        }
    }
}
