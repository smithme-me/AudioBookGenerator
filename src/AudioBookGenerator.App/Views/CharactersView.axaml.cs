using Avalonia.Controls;

namespace AudioBookGenerator.App.Views;

internal sealed partial class CharactersView : UserControl
{
    public CharactersView() => InitializeComponent();

    internal void FocusFilter()
    {
        FilterBox.Focus();
        FilterBox.SelectAll();
    }
}
