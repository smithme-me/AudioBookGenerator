using AudioBookGenerator.ViewModels;
using Avalonia.Controls;

namespace AudioBookGenerator.App.Views;

internal sealed partial class ChoiceWindow : Window
{
    public ChoiceWindow()
    {
        InitializeComponent();
        WindowTheming.Apply(this);
        Opened += (_, _) => ChoiceFilter.Focus();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is ChoiceViewModel choice)
        {
            choice.RequestClose += (_, _) => Close();
        }
    }
}
