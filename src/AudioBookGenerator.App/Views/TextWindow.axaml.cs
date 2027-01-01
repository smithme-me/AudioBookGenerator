using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AudioBookGenerator.App.Views;

/// <summary>Asks for one text; the result of <c>ShowDialog&lt;string?&gt;</c> is the text, or null on cancel.</summary>
internal sealed partial class TextWindow : Window
{
    public TextWindow(string title, string label, string initialText, string confirmText)
    {
        InitializeComponent();
        Title = title;
        LabelText.Text = label;
        AnswerBox.Text = initialText;
        ConfirmButton.Content = confirmText;
        WindowTheming.Apply(this);
        Opened += (_, _) =>
        {
            AnswerBox.Focus();
            AnswerBox.SelectAll();
        };
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e) => ConfirmButton.IsEnabled = !string.IsNullOrWhiteSpace(AnswerBox.Text);

    private void OnConfirm(object? sender, RoutedEventArgs e) => Close(AnswerBox.Text?.Trim());

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
