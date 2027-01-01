using AudioBookGenerator.ViewModels.Characters;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace AudioBookGenerator.App.Views;

internal sealed partial class ImportSampleWindow : Window
{
    public ImportSampleWindow()
    {
        InitializeComponent();
        WindowTheming.Apply(this);
        foreach (TextBox box in (TextBox[])[StartBox, EndBox])
        {
            box.LostFocus += OnTimeLeft;
            box.KeyDown += OnTimeKey;
        }
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is SampleImportViewModel import)
        {
            import.RequestClose += (_, _) => Close();
        }
    }

    // After the binding: it does not show the old time again when the view model refuses a text.
    private static void OnTimeLeft(object? sender, RoutedEventArgs e) => Dispatcher.UIThread.Post(() => TimeOf(sender as TextBox)?.UpdateTarget());

    private static void OnTimeKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && TimeOf(sender as TextBox) is { } time)
        {
            time.UpdateSource();
            time.UpdateTarget();
            e.Handled = true;
        }
    }

    private static BindingExpressionBase? TimeOf(TextBox? box) =>
        box is null ? null : BindingOperations.GetBindingExpressionBase(box, TextBox.TextProperty);
}
