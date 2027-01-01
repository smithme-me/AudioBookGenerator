using AudioBookGenerator.ViewModels.Audiobooks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace AudioBookGenerator.App.Views;

internal sealed partial class AudioView : UserControl
{
    private const int LanesOfWheel = 3;

    public AudioView() => InitializeComponent();

    // After the click: a button in a closed list has no command to run.
    private void OnNarratorChosen(object? sender, RoutedEventArgs e) => Dispatcher.UIThread.Post(() => NarratorButton.Flyout?.Hide());

    private void OnLaneClick(object? sender, LaneClickEventArgs e)
    {
        if (DataContext is AudioViewModel audio)
        {
            audio.Graph.OpenCard(e.Lane);
            (FlyoutBase.GetAttachedFlyout(Page) as Flyout)?.ShowAt(Page, showAtPointer: true);
        }
    }

    private void OnCardLeft(object? sender, RoutedEventArgs e) => Dispatcher.UIThread.Post(() => FlyoutBase.GetAttachedFlyout(Page)?.Hide());

    private void OnCardClosed(object? sender, EventArgs e) => (DataContext as AudioViewModel)?.Graph.CloseCard();

    private void OnRowClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is AudioViewModel audio && sender is RowButton { DataContext: GraphRowViewModel row } button)
        {
            audio.Graph.Select(row, button.IsAdded, button.IsRange);
        }
    }

    /// <summary>The list of narrators at the pointer, for the selection.</summary>
    private void OnRowMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (DataContext is AudioViewModel audio && sender is RowButton { DataContext: GraphRowViewModel row })
        {
            audio.Graph.SelectForMenu(row);
            audio.Narration.ListCommand.Execute(null);
            (NarratorButton.Flyout as Flyout)?.ShowAt(this, showAtPointer: true);
            e.Handled = true;
        }
    }

    /// <summary>The cursor goes into a line that the user just added.</summary>
    private void OnRephraseLoaded(object? sender, RoutedEventArgs e)
    {
        if (IsEffectivelyVisible && sender is TextBox { DataContext: RephraseViewModel { IsEmpty: true } } box)
        {
            box.Focus();
        }
    }

    /// <summary>Shift with the wheel, or a sideways move on a touchpad, moves the lines.</summary>
    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        double sideways = e.KeyModifiers.HasFlag(KeyModifiers.Shift) && e.Delta.X == 0 ? e.Delta.Y : e.Delta.X;
        if (sideways != 0)
        {
            LaneScroll.Value -= sideways * LanesOfWheel * TrackView.LaneWidth;
            e.Handled = true;
        }
    }

    /// <summary>A long series starts at the chapter that comes next.</summary>
    private void OnRowLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is AudioViewModel audio && sender is RowButton { DataContext: GraphRowViewModel row } button && audio.Graph.IsStart(row))
        {
            button.BringIntoView();
        }
    }
}
