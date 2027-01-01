using AudioBookGenerator.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;

namespace AudioBookGenerator.App.Views;

/// <summary>Keyboard work that has no view model: Ctrl+F focuses the search.</summary>
internal sealed partial class MainWindow : Window
{
    private bool _isShutDown;

    public MainWindow()
    {
        InitializeComponent();
        WindowTheming.Apply(this);
    }

    /// <summary>A text is saved when its box loses the focus, and a window that closes does not take the focus away.</summary>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        FocusManager.Focus(null);
        if (!_isShutDown && DataContext is MainViewModel { MustShutDown: true } main)
        {
            // The speech server would keep the graphics card, so the app ends only after the server stopped.
            e.Cancel = true;
            _isShutDown = true;
            Hide();
            EventTask.FireAndForget(ShutDownAsync(main), _ => Close());
        }

        base.OnClosing(e);
    }

    private async Task ShutDownAsync(MainViewModel main)
    {
        await main.ShutDownAsync();
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e is { KeyModifiers: KeyModifiers.Control, Key: Key.F } && Characters.IsEffectivelyVisible)
        {
            Characters.FocusFilter();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }
}
