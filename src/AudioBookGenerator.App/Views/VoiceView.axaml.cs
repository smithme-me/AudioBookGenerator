using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace AudioBookGenerator.App.Views;

internal sealed partial class VoiceView : UserControl
{
    public VoiceView() => InitializeComponent();

    // After the click: a button in a closed list has no command to run.
    private void OnVoiceChosen(object? sender, RoutedEventArgs e) => Dispatcher.UIThread.Post(() => OtherVoicesButton.Flyout?.Hide());
}
