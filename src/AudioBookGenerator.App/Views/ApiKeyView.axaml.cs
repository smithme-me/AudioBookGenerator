using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace AudioBookGenerator.App.Views;

/// <summary>The box for a new API key. It takes the focus when it opens.</summary>
internal sealed partial class ApiKeyView : UserControl
{
    public ApiKeyView() => InitializeComponent();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && IsVisible)
        {
            Dispatcher.UIThread.Post(() => ApiKeyBox.Focus());
        }
    }
}
